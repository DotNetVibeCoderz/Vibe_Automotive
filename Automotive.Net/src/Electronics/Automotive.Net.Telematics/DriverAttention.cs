namespace Automotive.Net.Telematics;

/// <summary>Eye state at one moment.</summary>
/// <param name="Closure">0 for open eyes, 1 for closed eyes. Ignored when no face is visible.</param>
public readonly record struct EyeSample(DateTimeOffset Time, double Closure, bool FaceVisible = true);

public enum DriverAttention { Unknown, Alert, Tired, Microsleep }

/// <param name="ClosedShare">Share of the visible time with eyes at least 80% closed (PERCLOS).</param>
public sealed record AttentionState(DriverAttention Attention, double ClosedShare, TimeSpan ClosedFor);

/// <summary>Reads eye samples from camera frames.</summary>
public interface IEyeTracker
{
    /// <param name="rgb">Three bytes for each pixel, row by row.</param>
    EyeSample Read(ReadOnlySpan<byte> rgb, int width, int height, DateTimeOffset time);
}

/// <summary>Estimates tiredness from eye closure over a sliding window. It assists a driver and is not a safety system.</summary>
/// <param name="window">Time considered; one minute is usual for PERCLOS.</param>
/// <param name="tiredShare">Closed share from which a driver counts as tired.</param>
/// <param name="microsleep">Uninterrupted closure that counts as microsleep.</param>
public sealed class AttentionMonitor(TimeSpan? window = null, double tiredShare = 0.15, TimeSpan? microsleep = null)
{
    private const double Closed = 0.8;
    private static readonly TimeSpan MaxGap = TimeSpan.FromSeconds(1), MinSeen = TimeSpan.FromSeconds(10);
    private readonly TimeSpan _window = window ?? TimeSpan.FromMinutes(1), _microsleep = microsleep ?? TimeSpan.FromSeconds(1.5);
    private readonly Queue<(DateTimeOffset Time, TimeSpan Length, bool Closed)> _spans = new();
    private EyeSample? _last;
    private TimeSpan _seen, _closed, _run;

    public AttentionState Add(EyeSample sample)
    {
        if (_last is { } last)
        {
            if (sample.Time < last.Time) throw new ArgumentException("Samples must arrive in time order.", nameof(sample));
            var length = sample.Time - last.Time;
            // Time without a face or without frames is unknown and counts for neither side.
            if (last.FaceVisible && sample.FaceVisible && length <= MaxGap)
            {
                bool closed = last.Closure >= Closed;
                _spans.Enqueue((sample.Time, length, closed));
                _seen += length;
                if (closed) { _closed += length; _run += length; } else _run = default;
            }
            else _run = default;
        }
        _last = sample;
        while (_spans.TryPeek(out var old) && sample.Time - old.Time > _window)
        {
            _spans.Dequeue(); _seen -= old.Length;
            if (old.Closed) _closed -= old.Length;
        }
        if (sample.Closure < Closed) _run = default;
        double share = _seen > TimeSpan.Zero ? _closed / _seen : 0;
        var state = !sample.FaceVisible ? DriverAttention.Unknown
            : _run >= _microsleep ? DriverAttention.Microsleep
            : _seen < MinSeen ? DriverAttention.Unknown
            : share >= tiredShare ? DriverAttention.Tired : DriverAttention.Alert;
        return new(state, share, _run);
    }
}
