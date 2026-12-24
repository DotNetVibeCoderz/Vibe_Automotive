using System.Globalization;
using System.Numerics.Tensors;
using System.Runtime.InteropServices;

namespace Automotive.Net.Signals;

/// <summary>Describes a measured or simulated quantity.</summary>
public sealed record SignalDefinition(string Name, string Unit, double Min = double.NegativeInfinity, double Max = double.PositiveInfinity, string? Description = null)
{
    public bool InRange(double value) => value >= Min && value <= Max;
}

/// <summary>Summary of a series.</summary>
public readonly record struct SeriesStatistics(int Count, double Min, double Max, double Mean, double StandardDeviation, double Rms);

/// <summary>
/// Samples of one signal. Times are seconds and must not decrease. Values live in two flat arrays,
/// which keeps long recordings compact and lets the statistics use SIMD.
/// </summary>
public sealed class TimeSeries
{
    private readonly List<double> _times;
    private readonly List<double> _values;

    public TimeSeries(SignalDefinition definition, int capacity = 0)
    {
        Definition = definition;
        _times = new(capacity);
        _values = new(capacity);
    }

    public TimeSeries(SignalDefinition definition, ReadOnlySpan<double> times, ReadOnlySpan<double> values) : this(definition, times.Length)
    {
        if (times.Length != values.Length) throw new ArgumentException("Times and values must have the same length.");
        for (int i = 1; i < times.Length; i++)
            if (times[i] < times[i - 1]) throw new ArgumentException("Times must not decrease.", nameof(times));
        _times.AddRange(times);
        _values.AddRange(values);
    }

    public SignalDefinition Definition { get; }
    public int Count => _times.Count;
    public ReadOnlySpan<double> Times => CollectionsMarshal.AsSpan(_times);
    public ReadOnlySpan<double> Values => CollectionsMarshal.AsSpan(_values);
    public double Duration => Count < 2 ? 0 : _times[^1] - _times[0];
    public double Last => Count == 0 ? double.NaN : _values[^1];

    public void Append(double time, double value)
    {
        if (Count > 0 && time < _times[^1]) throw new ArgumentException($"Time {time} is before the last sample at {_times[^1]}.", nameof(time));
        _times.Add(time);
        _values.Add(value);
    }

    /// <summary>Linear interpolation, clamped to the first and last sample.</summary>
    public double At(double time)
    {
        if (Count == 0) return double.NaN;
        int i = _times.BinarySearch(time);
        if (i >= 0) return _values[i];
        i = ~i;
        if (i == 0) return _values[0];
        if (i == Count) return _values[^1];
        double t0 = _times[i - 1], t1 = _times[i];
        return _values[i - 1] + (_values[i] - _values[i - 1]) * (time - t0) / (t1 - t0);
    }

    public SeriesStatistics Statistics()
    {
        if (Count == 0) return new(0, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN);
        var v = Values;
        double mean = TensorPrimitives.Sum(v) / v.Length;
        double meanSquare = TensorPrimitives.SumOfSquares(v) / v.Length;
        double variance = 0;
        foreach (var x in v) variance += (x - mean) * (x - mean);
        return new(v.Length, TensorPrimitives.Min(v), TensorPrimitives.Max(v), mean,
            v.Length < 2 ? 0 : Math.Sqrt(variance / (v.Length - 1)), Math.Sqrt(meanSquare));
    }

    /// <summary>Samples the series at a fixed interval.</summary>
    public TimeSeries Resample(double interval)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(interval);
        if (Count == 0) return new(Definition);
        int n = (int)Math.Floor(Duration / interval + 1e-9) + 1;
        var result = new TimeSeries(Definition, n);
        ReadOnlySpan<double> t = Times, v = Values;
        int j = 0;
        for (int i = 0; i < n; i++)
        {
            double time = t[0] + i * interval;
            while (j < t.Length - 2 && t[j + 1] <= time) j++;
            double span = j + 1 < t.Length ? t[j + 1] - t[j] : 0;
            double value = span <= 0 ? v[j] : v[j] + (v[j + 1] - v[j]) * Math.Clamp((time - t[j]) / span, 0, 1);
            result.Append(time, value);
        }
        return result;
    }

    public TimeSeries Slice(double from, double to)
    {
        var result = new TimeSeries(Definition);
        for (int i = 0; i < Count; i++)
            if (_times[i] >= from && _times[i] <= to) result.Append(_times[i], _values[i]);
        return result;
    }

    /// <summary>Trapezoidal integral over time.</summary>
    public double Integrate()
    {
        double sum = 0;
        for (int i = 1; i < Count; i++) sum += (_times[i] - _times[i - 1]) * (_values[i] + _values[i - 1]) / 2;
        return sum;
    }

    /// <summary>Central-difference derivative.</summary>
    public TimeSeries Derivative(string name, string unit)
    {
        var result = new TimeSeries(new(name, unit), Count);
        for (int i = 0; i < Count; i++)
        {
            int a = Math.Max(0, i - 1), b = Math.Min(Count - 1, i + 1);
            double dt = _times[b] - _times[a];
            result.Append(_times[i], dt > 0 ? (_values[b] - _values[a]) / dt : 0);
        }
        return result;
    }

    /// <summary>Centred moving average over <paramref name="window"/> samples.</summary>
    public TimeSeries Smooth(int window)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(window, 1);
        var prefix = new double[Count + 1];
        for (int i = 0; i < Count; i++) prefix[i + 1] = prefix[i] + _values[i];
        var result = new TimeSeries(Definition, Count);
        int half = window / 2;
        for (int i = 0; i < Count; i++)
        {
            int a = Math.Max(0, i - half), b = Math.Min(Count, i + half + 1);
            result.Append(_times[i], (prefix[b] - prefix[a]) / (b - a));
        }
        return result;
    }

    public override string ToString() => $"{Definition.Name} [{Definition.Unit}] × {Count}";
}

/// <summary>A named group of series from one test, drive or simulation.</summary>
public sealed class MeasurementSet
{
    private readonly Dictionary<string, TimeSeries> _series = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<TimeSeries> Series => _series.Values;
    public TimeSeries this[string name] => _series.TryGetValue(name, out var s) ? s
        : throw new KeyNotFoundException($"Signal '{name}' was not recorded. Available: {string.Join(", ", _series.Keys)}.");
    public bool Contains(string name) => _series.ContainsKey(name);
    public bool TryGet(string name, out TimeSeries? series) => _series.TryGetValue(name, out series);

    public TimeSeries Add(SignalDefinition definition, int capacity = 0) => Add(new TimeSeries(definition, capacity));

    public TimeSeries Add(TimeSeries series)
    {
        _series.Add(series.Definition.Name, series);
        return series;
    }

    /// <summary>Writes one row per timestamp of the first series; other signals are interpolated.</summary>
    public void WriteCsv(TextWriter writer)
    {
        if (_series.Count == 0) return;
        var all = _series.Values.ToArray();
        writer.Write("time_s");
        foreach (var s in all) writer.Write($",{s.Definition.Name}[{s.Definition.Unit}]");
        writer.Write('\n');
        for (int i = 0; i < all[0].Count; i++)
        {
            double t = all[0].Times[i];
            writer.Write(t.ToString("0.######", CultureInfo.InvariantCulture));
            foreach (var s in all)
            {
                writer.Write(',');
                writer.Write((s.Count > i && s.Times[i] == t ? s.Values[i] : s.At(t)).ToString("G9", CultureInfo.InvariantCulture));
            }
            writer.Write('\n');
        }
    }

    /// <summary>Reads the format written by <see cref="WriteCsv"/>: a time column, then <c>name[unit]</c> columns.</summary>
    public static MeasurementSet ReadCsv(TextReader reader)
    {
        var header = reader.ReadLine()?.Split(',') ?? throw new FormatException("The CSV file is empty.");
        var set = new MeasurementSet();
        var columns = header.Skip(1).Select(h =>
        {
            int b = h.IndexOf('[');
            return set.Add(b < 0 ? new SignalDefinition(h.Trim(), "") : new SignalDefinition(h[..b].Trim(), h[(b + 1)..].TrimEnd().TrimEnd(']')));
        }).ToArray();
        int row = 1;
        while (reader.ReadLine() is { } line)
        {
            row++;
            if (line.Length == 0) continue;
            var cells = line.Split(',');
            if (cells.Length != header.Length) throw new FormatException($"Row {row} has {cells.Length} columns, expected {header.Length}.");
            double t = double.Parse(cells[0], CultureInfo.InvariantCulture);
            for (int c = 0; c < columns.Length; c++)
                if (cells[c + 1].Length > 0) columns[c].Append(t, double.Parse(cells[c + 1], CultureInfo.InvariantCulture));
        }
        return set;
    }
}
