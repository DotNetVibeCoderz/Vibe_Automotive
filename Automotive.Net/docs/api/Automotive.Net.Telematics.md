# Automotive.Net.Telematics

[All packages](README.md)

## AttentionMonitor

`class` in `Automotive.Net.Telematics`

Estimates tiredness from eye closure over a sliding window. It assists a driver and is not a safety system.

| Member | Description |
|---|---|
| `new AttentionMonitor(TimeSpan? window = default, double tiredShare = 0.15, TimeSpan? microsleep = default)` | Estimates tiredness from eye closure over a sliding window. It assists a driver and is not a safety system. |
| `AttentionState Add(EyeSample sample)` |  |

## AttentionState

`record` in `Automotive.Net.Telematics`

| Member | Description |
|---|---|
| `new AttentionState(DriverAttention Attention, double ClosedShare, TimeSpan ClosedFor)` |  |
| `DriverAttention Attention` |  |
| `double ClosedShare` | Share of the visible time with eyes at least 80% closed (PERCLOS). |
| `TimeSpan ClosedFor` |  |

## DriverAttention

`enum` in `Automotive.Net.Telematics`

Values: `Unknown`, `Alert`, `Tired`, `Microsleep`

## DriverBehavior

`record` in `Automotive.Net.Telematics`

Driving events per 100 km and a 0–100 score.

| Member | Description |
|---|---|
| `new DriverBehavior(int HarshBraking, int HarshAcceleration, int HarshCornering, int SpeedingSamples, double IdleMinutes, double DistanceKm, double Score)` | Driving events per 100 km and a 0–100 score. |
| `int HarshBraking` |  |
| `int HarshAcceleration` |  |
| `int HarshCornering` |  |
| `int SpeedingSamples` |  |
| `double IdleMinutes` |  |
| `double DistanceKm` |  |
| `double Score` |  |

## EyeSample

`struct` in `Automotive.Net.Telematics`

Eye state at one moment.

| Member | Description |
|---|---|
| `new EyeSample(DateTimeOffset Time, double Closure, bool FaceVisible = true)` | Eye state at one moment. |
| `DateTimeOffset Time` |  |
| `double Closure` | 0 for open eyes, 1 for closed eyes. Ignored when no face is visible. |
| `bool FaceVisible` |  |

## GeoFence

`record` in `Automotive.Net.Telematics`

A polygon area, for example a depot or a restricted zone.

| Member | Description |
|---|---|
| `new GeoFence(string Id, string Name, IReadOnlyList<GeoPoint> Vertices)` | A polygon area, for example a depot or a restricted zone. |
| `string Id` |  |
| `string Name` |  |
| `IReadOnlyList<GeoPoint> Vertices` |  |
| `bool Contains(GeoPoint p)` | Even-odd test. Fences must not cross the 180° meridian. |
| `IEnumerable<ValueTuple<TelemetryPacket, bool>> Crossings(IEnumerable<TelemetryPacket> track)` | Entry and exit events along a track. |

## GeoPoint

`struct` in `Automotive.Net.Telematics`

WGS84 position in degrees.

| Member | Description |
|---|---|
| `new GeoPoint(double Latitude, double Longitude)` | WGS84 position in degrees. |
| `double Latitude` |  |
| `double Longitude` |  |
| `double DistanceKm(GeoPoint other)` | Great-circle distance in kilometres. |

## IEyeTracker

`interface` in `Automotive.Net.Telematics`

Reads eye samples from camera frames.

| Member | Description |
|---|---|
| `EyeSample Read(ReadOnlySpan<byte> rgb, int width, int height, DateTimeOffset time)` |  |

## TelemetryBuffer

`class` in `Automotive.Net.Telematics`

Bounded buffer between a vehicle and the server. When the link is down, the oldest packets are dropped first.

| Member | Description |
|---|---|
| `new TelemetryBuffer(int capacity = 10000)` | Bounded buffer between a vehicle and the server. When the link is down, the oldest packets are dropped first. |
| `int Count` | Packets that still have to be sent, including a batch that failed. |
| `void Add(TelemetryPacket packet)` |  |
| `Task<int> FlushAsync(Func<IReadOnlyList<TelemetryPacket>, CancellationToken, ValueTask<bool>> send, int batchSize = 200, CancellationToken cancellationToken = default)` | Sends batches until the buffer is empty or a send fails. A failed batch is kept and can be sent again. |

## TelemetryPacket

`record` in `Automotive.Net.Telematics`

One telemetry report from a vehicle.

| Member | Description |
|---|---|
| `new TelemetryPacket(string VehicleId, DateTimeOffset Time, GeoPoint Position, double SpeedKph, bool IgnitionOn, double? OdometerKm = default, double? FuelPercent = default, double? SocPercent = default, double? AccelerationMs2 = default, double? LateralMs2 = default, double? EngineRpm = default)` | One telemetry report from a vehicle. |
| `string VehicleId` |  |
| `DateTimeOffset Time` |  |
| `GeoPoint Position` |  |
| `double SpeedKph` |  |
| `bool IgnitionOn` |  |
| `double? OdometerKm` |  |
| `double? FuelPercent` |  |
| `double? SocPercent` |  |
| `double? AccelerationMs2` |  |
| `double? LateralMs2` |  |
| `double? EngineRpm` |  |

## Trip

`record` in `Automotive.Net.Telematics`

| Member | Description |
|---|---|
| `new Trip(string VehicleId, DateTimeOffset Start, DateTimeOffset End, double DistanceKm, double MaxSpeedKph, double IdleMinutes, IReadOnlyList<TelemetryPacket> Track)` |  |
| `string VehicleId` |  |
| `DateTimeOffset Start` |  |
| `DateTimeOffset End` |  |
| `double DistanceKm` |  |
| `double MaxSpeedKph` |  |
| `double IdleMinutes` |  |
| `IReadOnlyList<TelemetryPacket> Track` |  |
| `TimeSpan Duration` |  |
| `double AverageSpeedKph` |  |

## TripAnalyzer

`static class` in `Automotive.Net.Telematics`

| Member | Description |
|---|---|
| `IReadOnlyList<Trip> Detect(IEnumerable<TelemetryPacket> packets, TimeSpan? maxGap = default)` | Splits a vehicle's track into trips at ignition-off or after a reporting gap. |
| `DriverBehavior Score(Trip trip, double speedLimitKph = 100)` |  |
