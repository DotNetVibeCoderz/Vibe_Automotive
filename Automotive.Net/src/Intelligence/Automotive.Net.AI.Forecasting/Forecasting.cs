namespace Automotive.Net.AI.Forecasting;

/// <summary>Forecast with an interval that widens over the horizon.</summary>
public sealed record Forecast(string Method, double[] Values, double[] Lower, double[] Upper);

/// <summary>Fits a history and extrapolates it.</summary>
public interface IForecaster
{
    string Name { get; }

    /// <summary>Smallest history the method can work with.</summary>
    int MinimumHistory { get; }
    Forecast Forecast(ReadOnlySpan<double> history, int horizon);
}

/// <summary>Repeats the last season. The baseline every other method has to beat.</summary>
public sealed class SeasonalNaive(int season = 12) : IForecaster
{
    public string Name => "Seasonal naive";
    public int MinimumHistory => season + 1;

    public Forecast Forecast(ReadOnlySpan<double> history, int horizon)
    {
        Guard.History(this, history, horizon);
        var y = history.ToArray();
        double sigma = Math.Sqrt(Enumerable.Range(season, y.Length - season).Average(i => (y[i] - y[i - season]) * (y[i] - y[i - season])));
        return Guard.Build(Name, [.. Enumerable.Range(0, horizon).Select(h => y[y.Length - season + h % season])], h => sigma * Math.Sqrt(1 + h / season));
    }
}

/// <summary>Holt-Winters exponential smoothing with a damped trend. Smoothing factors are fitted by grid search on one-step errors.</summary>
/// <param name="season">Season length, or 1 for no seasonality.</param>
public sealed class HoltWinters(int season = 12, bool multiplicative = false, double damping = 0.98) : IForecaster
{
    public string Name => season > 1 ? "Holt-Winters" : "Holt";
    public int MinimumHistory => season > 1 ? 2 * season : 4;

    public Forecast Forecast(ReadOnlySpan<double> history, int horizon)
    {
        Guard.History(this, history, horizon);
        var y = history.ToArray();
        bool scale = multiplicative && y.All(v => v > 0);
        double[] grid = [0.02, 0.05, 0.1, 0.2, 0.35, 0.5, 0.7, 0.9], seasonal = season > 1 ? grid : [0];
        (double A, double B, double G, double Error) best = (0.2, 0.05, 0.1, double.PositiveInfinity);
        foreach (double a in grid)
            foreach (double b in grid)
            {
                if (b > a) break; // a trend that reacts faster than the level is unstable
                foreach (double g in seasonal)
                {
                    double e = Run(y, a, b, g, scale, 0).MeanSquare;
                    if (e < best.Error) best = (a, b, g, e);
                }
            }
        var fit = Run(y, best.A, best.B, best.G, scale, horizon);
        double sigma = Math.Sqrt(fit.MeanSquare);
        return Guard.Build(Name, fit.Forecast, h => sigma * Math.Sqrt(1 + h * best.A * best.A * (1 + h * best.B)));
    }

    private (double MeanSquare, double[] Forecast) Run(double[] y, double a, double b, double g, bool scale, int horizon)
    {
        int m = Math.Max(1, season);
        var s = new double[m];
        double level, trend;
        if (season > 1)
        {
            double first = y.Take(m).Average(), second = y.Skip(m).Take(m).Average();
            trend = (second - first) / m;
            level = first - trend * (m + 1) / 2;
            for (int i = 0; i < m; i++) { double expected = level + trend * (i + 1); s[i] = scale ? y[i] / Math.Max(expected, 1e-9) : y[i] - expected; }
        }
        else { level = y[0]; trend = (y[3] - y[0]) / 3; s[0] = scale ? 1 : 0; }
        double sum = 0; int count = 0;
        for (int i = 0; i < y.Length; i++)
        {
            double season_ = s[i % m], baseline = level + damping * trend, e = y[i] - (scale ? baseline * season_ : baseline + season_);
            if (i >= m) { sum += e * e; count++; }
            double next = a * (scale ? y[i] / Math.Max(season_, 1e-9) : y[i] - season_) + (1 - a) * baseline;
            trend = b * (next - level) + (1 - b) * damping * trend;
            level = next;
            s[i % m] = g * (scale ? y[i] / Math.Max(level, 1e-9) : y[i] - level) + (1 - g) * season_;
        }
        var f = new double[horizon];
        double k = 0;
        for (int h = 0; h < horizon; h++)
        {
            k += Math.Pow(damping, h + 1);
            double baseline = level + k * trend, x = s[(y.Length + h) % m];
            f[h] = scale ? baseline * x : baseline + x;
        }
        return (sum / Math.Max(1, count), f);
    }
}

/// <summary>Croston's method with the Syntetos-Boylan correction, for spare parts that sell only now and then.</summary>
public sealed class Croston(double alpha = 0.1) : IForecaster
{
    public string Name => "Croston-SBA";
    public int MinimumHistory => 4;

    public Forecast Forecast(ReadOnlySpan<double> history, int horizon)
    {
        Guard.History(this, history, horizon);
        double size = 0, interval = 0; int gap = 0; bool started = false;
        foreach (double y in history)
        {
            gap++;
            if (y <= 0) continue;
            (size, interval) = started ? (size + alpha * (y - size), interval + alpha * (gap - interval)) : (y, gap);
            started = true; gap = 0;
        }
        double rate = started ? (1 - alpha / 2) * size / interval : 0, mean = 0, square = 0;
        foreach (double y in history) mean += y / history.Length;
        foreach (double y in history) square += (y - mean) * (y - mean) / history.Length;
        return Guard.Build(Name, [.. Enumerable.Repeat(rate, horizon)], _ => Math.Sqrt(square));
    }
}

/// <summary>Accuracy over all backtest folds.</summary>
/// <param name="Mase">Error relative to a seasonal naive forecast. Below 1 is better than naive.</param>
/// <param name="Coverage">Share of actual values inside the forecast interval. The target is 0.9.</param>
public sealed record BacktestScore(string Method, double MeanAbsoluteError, double Wape, double Mase, double Bias, double Coverage);

/// <summary>Rolling-origin evaluation: every fold trains only on data from before the period it predicts.</summary>
public static class Backtest
{
    public static BacktestScore Run(IForecaster method, ReadOnlySpan<double> history, int horizon, int folds = 4, int season = 12)
    {
        int first = history.Length - horizon * folds;
        if (first < Math.Max(method.MinimumHistory, season + 1))
            throw new ArgumentException($"{method.Name} needs more history for {folds} folds of {horizon} periods.", nameof(history));
        double error = 0, actual = 0, bias = 0, scale = 0; int inside = 0, n = horizon * folds;
        for (int i = season; i < first; i++) scale += Math.Abs(history[i] - history[i - season]) / (first - season);
        for (int f = 0; f < folds; f++)
        {
            int origin = first + f * horizon;
            var result = method.Forecast(history[..origin], horizon);
            for (int h = 0; h < horizon; h++)
            {
                double y = history[origin + h], e = result.Values[h] - y;
                error += Math.Abs(e); bias += e; actual += Math.Abs(y);
                if (y >= result.Lower[h] && y <= result.Upper[h]) inside++;
            }
        }
        double mae = error / n;
        return new(method.Name, mae, actual > 0 ? error / actual : double.NaN, scale > 0 ? mae / scale : double.NaN, bias / n, (double)inside / n);
    }

    /// <summary>Scores all methods and forecasts with the most accurate one.</summary>
    public static (Forecast Forecast, IReadOnlyList<BacktestScore> Scores) Best(ReadOnlySpan<double> history, int horizon, int season = 12, int folds = 4, params IReadOnlyList<IForecaster> methods)
    {
        if (methods.Count == 0) methods = [new SeasonalNaive(season), new HoltWinters(season), new HoltWinters(1), new Croston()];
        var scored = new List<(IForecaster Method, BacktestScore Score)>();
        foreach (var m in methods)
            if (history.Length - horizon * folds >= Math.Max(m.MinimumHistory, season + 1)) scored.Add((m, Run(m, history, horizon, folds, season)));
        if (scored.Count == 0) throw new ArgumentException("The history is too short to compare methods.", nameof(history));
        scored.Sort((a, b) => a.Score.MeanAbsoluteError.CompareTo(b.Score.MeanAbsoluteError));
        return (scored[0].Method.Forecast(history, horizon), [.. scored.Select(s => s.Score)]);
    }
}

internal static class Guard
{
    public static void History(IForecaster f, ReadOnlySpan<double> history, int horizon)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(horizon, 1);
        if (history.Length < f.MinimumHistory) throw new ArgumentException($"{f.Name} needs at least {f.MinimumHistory} periods, got {history.Length}.", nameof(history));
    }

    /// <summary>Demand cannot be negative, so values and bounds are clipped at zero. The interval covers about 90%.</summary>
    public static Forecast Build(string name, double[] values, Func<int, double> sigma) =>
        new(name, [.. values.Select(v => Math.Max(0, v))], [.. values.Select((v, h) => Math.Max(0, v - 1.645 * sigma(h)))], [.. values.Select((v, h) => Math.Max(0, v + 1.645 * sigma(h)))]);
}
