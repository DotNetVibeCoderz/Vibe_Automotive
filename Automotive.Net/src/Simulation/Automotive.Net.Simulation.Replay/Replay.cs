using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Automotive.Net.Signals;

namespace Automotive.Net.Simulation.Replay;

/// <summary>
/// Compact binary storage for simulation results (<c>.amrun</c>): a small header and Brotli-compressed columns.
/// Values are stored as 32-bit floats and times as 64-bit floats.
/// </summary>
public static class RunFile
{
    private static ReadOnlySpan<byte> Magic => "AMRUN\0\0\x01"u8;

    public static void Save(string path, SimulationResult result)
    {
        using var file = File.Create(path);
        Save(file, result);
    }

    public static SimulationResult Load(string path)
    {
        using var file = File.OpenRead(path);
        return Load(file);
    }

    public static void Save(Stream stream, SimulationResult result)
    {
        stream.Write(Magic);
        using var brotli = new BrotliStream(stream, CompressionLevel.Fastest, leaveOpen: true);
        using var w = new BinaryWriter(brotli);
        w.Write(result.RunId);
        w.Write(result.ScenarioName);
        w.Write(result.VehicleId);
        w.Write(result.Engine);
        w.Write((byte)result.Status);
        w.Write(result.Metrics.Count);
        foreach (var m in result.Metrics) { w.Write(m.Name); w.Write(m.Value); w.Write(m.Unit); }
        w.Write(result.Signals.Series.Count);
        foreach (var s in result.Signals.Series)
        {
            w.Write(s.Definition.Name);
            w.Write(s.Definition.Unit);
            w.Write(s.Count);
            foreach (var t in s.Times) w.Write(t);
            foreach (var v in s.Values) w.Write((float)v);
        }
    }

    public static SimulationResult Load(Stream stream)
    {
        Span<byte> magic = stackalloc byte[Magic.Length];
        if (stream.ReadAtLeast(magic, magic.Length, throwOnEndOfStream: false) < magic.Length || !magic.SequenceEqual(Magic))
            throw new InvalidDataException("This is not an Automotive.Net run file, or it was written by a newer version.");
        using var r = new BinaryReader(new BrotliStream(stream, CompressionMode.Decompress, leaveOpen: true));
        string id = r.ReadString(), scenario = r.ReadString(), vehicle = r.ReadString(), engine = r.ReadString();
        var status = (SimulationStatus)r.ReadByte();
        var metrics = new Metric[Count(r, 10_000)];
        for (int i = 0; i < metrics.Length; i++) metrics[i] = new(r.ReadString(), r.ReadDouble(), r.ReadString());
        var set = new MeasurementSet();
        for (int i = Count(r, 10_000); i > 0; i--)
        {
            var definition = new SignalDefinition(r.ReadString(), r.ReadString());
            int n = Count(r, 100_000_000);
            // Read in blocks, so a corrupt count fails at the end of the data instead of allocating everything first.
            var times = ReadBlock(r, n, sizeof(double), BinaryPrimitives.ReadDoubleLittleEndian);
            var values = ReadBlock(r, n, sizeof(float), b => BinaryPrimitives.ReadSingleLittleEndian(b));
            set.Add(new TimeSeries(definition, CollectionsMarshal.AsSpan(times), CollectionsMarshal.AsSpan(values)));
        }
        return new() { RunId = id, ScenarioName = scenario, VehicleId = vehicle, Engine = engine, Status = status, Metrics = metrics, Signals = set };
    }

    private delegate double Reader(ReadOnlySpan<byte> bytes);

    private static List<double> ReadBlock(BinaryReader r, int n, int size, Reader read)
    {
        var result = new List<double>();
        var buffer = new byte[size * Math.Min(n, 4096)];
        while (n > 0)
        {
            int take = Math.Min(n, 4096);
            var span = buffer.AsSpan(0, take * size);
            r.BaseStream.ReadExactly(span);
            for (int i = 0; i < take; i++) result.Add(read(span[(i * size)..]));
            n -= take;
        }
        return result;
    }

    private static int Count(BinaryReader r, int max)
    {
        int n = r.ReadInt32();
        return n >= 0 && n <= max ? n : throw new InvalidDataException($"Invalid element count {n}.");
    }
}

/// <summary>Vehicle pose at a moment of a replay.</summary>
public readonly record struct ReplayFrame(double Time, double X, double Y, double Heading, double SpeedKph, double Steering);

/// <summary>Plays a recorded run at any speed, forwards or backwards. The caller supplies the clock.</summary>
public sealed class ReplayPlayer(SimulationResult result)
{
    private readonly MeasurementSet _signals = result.Signals;

    public double Duration { get; } = result.Signals[SimulationSignals.Speed].Duration;
    public double Position { get; private set; }
    public double Rate { get; set; } = 1;
    public bool Loop { get; set; }
    public bool IsAtEnd => !Loop && (Rate >= 0 ? Position >= Duration : Position <= 0);

    public void Seek(double seconds) => Position = Math.Clamp(seconds, 0, Duration);

    /// <summary>Moves by elapsed wall time and returns the interpolated pose.</summary>
    public ReplayFrame Advance(double elapsedSeconds)
    {
        double next = Position + elapsedSeconds * Rate;
        Position = Loop && Duration > 0 ? (next % Duration + Duration) % Duration : Math.Clamp(next, 0, Duration);
        return FrameAt(Position);
    }

    public ReplayFrame FrameAt(double t) => new(t, Get(SimulationSignals.X, t), Get(SimulationSignals.Y, t), Get(SimulationSignals.Heading, t),
        Get(SimulationSignals.Speed, t), Get(SimulationSignals.Steering, t));

    private double Get(string name, double t) => _signals.TryGet(name, out var s) ? s!.At(t) : 0;
}
