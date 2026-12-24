using System.Threading.Channels;

namespace Automotive.Net.Telematics;

/// <summary>WGS84 position in degrees.</summary>
public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    /// <summary>Great-circle distance in kilometres.</summary>
    public double DistanceKm(GeoPoint other)
    {
        double p = Math.PI / 180, dLat = (other.Latitude - Latitude) * p, dLon = (other.Longitude - Longitude) * p;
        double h = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(Latitude * p) * Math.Cos(other.Latitude * p) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * 6371.0088 * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }
}

/// <summary>One telemetry report from a vehicle.</summary>
public sealed record TelemetryPacket(string VehicleId, DateTimeOffset Time, GeoPoint Position, double SpeedKph, bool IgnitionOn,
    double? OdometerKm = null, double? FuelPercent = null, double? SocPercent = null, double? AccelerationMs2 = null, double? LateralMs2 = null, double? EngineRpm = null);

/// <summary>A polygon area, for example a depot or a restricted zone.</summary>
public sealed record GeoFence(string Id, string Name, IReadOnlyList<GeoPoint> Vertices)
{
    /// <summary>Even-odd test. Fences must not cross the 180° meridian.</summary>
    public bool Contains(GeoPoint p)
    {
        bool inside = false;
        for (int i = 0, j = Vertices.Count - 1; i < Vertices.Count; j = i++)
        {
            var (a, b) = (Vertices[i], Vertices[j]);
            if (a.Latitude > p.Latitude != b.Latitude > p.Latitude
                && p.Longitude < (b.Longitude - a.Longitude) * (p.Latitude - a.Latitude) / (b.Latitude - a.Latitude) + a.Longitude) inside = !inside;
        }
        return inside;
    }

    /// <summary>Entry and exit events along a track.</summary>
    public IEnumerable<(TelemetryPacket Packet, bool Entered)> Crossings(IEnumerable<TelemetryPacket> track)
    {
        bool? previous = null;
        foreach (var p in track)
        {
            bool now = Contains(p.Position);
            if (previous is { } was && was != now) yield return (p, now);
            previous = now;
        }
    }
}

/// <summary>Driving events per 100 km and a 0–100 score.</summary>
public sealed record DriverBehavior(int HarshBraking, int HarshAcceleration, int HarshCornering, int SpeedingSamples, double IdleMinutes, double DistanceKm, double Score);

public sealed record Trip(string VehicleId, DateTimeOffset Start, DateTimeOffset End, double DistanceKm, double MaxSpeedKph, double IdleMinutes, IReadOnlyList<TelemetryPacket> Track)
{
    public TimeSpan Duration => End - Start;
    public double AverageSpeedKph => Duration.TotalHours > 0 ? DistanceKm / Duration.TotalHours : 0;
}

public static class TripAnalyzer
{
    /// <summary>Splits a vehicle's track into trips at ignition-off or after a reporting gap.</summary>
    public static IReadOnlyList<Trip> Detect(IEnumerable<TelemetryPacket> packets, TimeSpan? maxGap = null)
    {
        var gap = maxGap ?? TimeSpan.FromMinutes(5);
        var trips = new List<Trip>();
        foreach (var vehicle in packets.GroupBy(p => p.VehicleId))
        {
            var current = new List<TelemetryPacket>();
            foreach (var p in vehicle.OrderBy(p => p.Time))
            {
                if (current.Count > 0 && (!p.IgnitionOn || p.Time - current[^1].Time > gap)) Close();
                if (p.IgnitionOn) current.Add(p);
            }
            Close();

            void Close()
            {
                if (current.Count > 1)
                {
                    double km = 0, idle = 0;
                    for (int i = 1; i < current.Count; i++)
                    {
                        km += current[i - 1].Position.DistanceKm(current[i].Position);
                        if (current[i - 1].SpeedKph < 1) idle += (current[i].Time - current[i - 1].Time).TotalMinutes;
                    }
                    if (km > 0.05) trips.Add(new(vehicle.Key, current[0].Time, current[^1].Time, km, current.Max(p => p.SpeedKph), idle, [.. current]));
                }
                current.Clear();
            }
        }
        return trips;
    }

    public static DriverBehavior Score(Trip trip, double speedLimitKph = 100)
    {
        int brake = Count(p => p.AccelerationMs2 < -3.5), accelerate = Count(p => p.AccelerationMs2 > 3.0), corner = Count(p => Math.Abs(p.LateralMs2 ?? 0) > 4.0);
        int speeding = trip.Track.Count(p => p.SpeedKph > speedLimitKph);
        double per100 = 100 / Math.Max(trip.DistanceKm, 5);
        double penalty = (brake * 3 + accelerate * 2 + corner * 2.5) * per100 * 0.5 + 40.0 * speeding / trip.Track.Count + Math.Min(10, trip.IdleMinutes * 0.3);
        return new(brake, accelerate, corner, speeding, trip.IdleMinutes, trip.DistanceKm, Math.Round(Math.Clamp(100 - penalty, 0, 100), 1));

        // Consecutive samples over the threshold are one event.
        int Count(Func<TelemetryPacket, bool> over)
        {
            int n = 0;
            bool active = false;
            foreach (var p in trip.Track)
            {
                bool now = over(p);
                if (now && !active) n++;
                active = now;
            }
            return n;
        }
    }
}

/// <summary>Bounded buffer between a vehicle and the server. When the link is down, the oldest packets are dropped first.</summary>
public sealed class TelemetryBuffer(int capacity = 10_000)
{
    private readonly Channel<TelemetryPacket> _channel = Channel.CreateBounded<TelemetryPacket>(new BoundedChannelOptions(capacity) { FullMode = BoundedChannelFullMode.DropOldest });
    private List<TelemetryPacket>? _failed;

    /// <summary>Packets that still have to be sent, including a batch that failed.</summary>
    public int Count => _channel.Reader.Count + (_failed?.Count ?? 0);
    public void Add(TelemetryPacket packet) => _channel.Writer.TryWrite(packet);

    /// <summary>Sends batches until the buffer is empty or a send fails. A failed batch is kept and can be sent again.</summary>
    public async Task<int> FlushAsync(Func<IReadOnlyList<TelemetryPacket>, CancellationToken, ValueTask<bool>> send, int batchSize = 200, CancellationToken cancellationToken = default)
    {
        int sent = 0;
        while (true)
        {
            if (_failed is null)
            {
                var batch = new List<TelemetryPacket>(batchSize);
                while (batch.Count < batchSize && _channel.Reader.TryRead(out var p)) batch.Add(p);
                if (batch.Count == 0) return sent;
                _failed = batch;
            }
            if (!await send(_failed, cancellationToken).ConfigureAwait(false)) return sent;
            sent += _failed.Count;
            _failed = null;
        }
    }
}
