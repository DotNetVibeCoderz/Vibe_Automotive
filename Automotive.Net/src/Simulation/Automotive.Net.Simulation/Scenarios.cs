using Automotive.Net.Units;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Simulation;

/// <summary>Pedals and steering. Throttle and brake are 0–1; steering is the road-wheel angle in radians, left positive.</summary>
public readonly record struct DriverInputs(double Throttle, double Brake, double Steering);

/// <summary>What the driver can see. SI units; heading is counter-clockwise from +X.</summary>
public readonly record struct VehicleMotion(double Time, double X, double Y, double Heading, double Speed, double Distance);

/// <summary>Turns the current motion into pedal and steering inputs. Create a new driver for every run.</summary>
public interface IDriver
{
    DriverInputs Drive(in VehicleMotion motion, double dt);
}

/// <summary>Road grade and grip along the driven distance.</summary>
public interface IRoad
{
    double GradeAt(double distance);
    double FrictionAt(double distance);
}

public sealed record FlatRoad(double Friction = 1.0, double Grade = 0) : IRoad
{
    public double GradeAt(double distance) => Grade;
    public double FrictionAt(double distance) => Friction;
}

/// <summary>Road made of consecutive segments; the last one continues forever.</summary>
public sealed record SegmentedRoad(IReadOnlyList<(double Length, double Grade, double Friction)> Segments) : IRoad
{
    public double GradeAt(double distance) => Find(distance).Grade;
    public double FrictionAt(double distance) => Find(distance).Friction;

    private (double Length, double Grade, double Friction) Find(double distance)
    {
        foreach (var s in Segments)
        {
            if (distance < s.Length) return s;
            distance -= s.Length;
        }
        return Segments[^1];
    }
}

/// <summary>A target speed over time.</summary>
public sealed record DriveCycle(string Name, double[] Time, double[] SpeedKph)
{
    public double Duration => Time[^1];

    public double SpeedAt(double time)
    {
        int i = Array.BinarySearch(Time, time);
        if (i >= 0) return SpeedKph[i] / 3.6;
        i = ~i;
        if (i == 0) return SpeedKph[0] / 3.6;
        if (i == Time.Length) return SpeedKph[^1] / 3.6;
        double f = (time - Time[i - 1]) / (Time[i] - Time[i - 1]);
        return (SpeedKph[i - 1] + f * (SpeedKph[i] - SpeedKph[i - 1])) / 3.6;
    }

    /// <summary>Distance in kilometres.</summary>
    public double DistanceKm => Enumerable.Range(1, Time.Length - 1).Sum(i => (Time[i] - Time[i - 1]) * (SpeedKph[i] + SpeedKph[i - 1]) / 2) / 3600;
}

/// <summary>Regulatory and synthetic speed profiles.</summary>
public static class DriveCycles
{
    // UN R83 type I test, including the plateaus for manual gear changes.
    private static readonly (double T, double V)[] Ece15 =
        [(0, 0), (11, 0), (15, 15), (23, 15), (25, 10), (28, 0), (49, 0), (54, 15), (56, 15), (61, 32), (85, 32), (93, 10), (96, 0), (117, 0), (122, 15), (124, 15), (133, 35), (135, 35), (143, 50), (155, 50), (163, 35), (178, 35), (185, 10), (188, 0), (195, 0)];

    private static readonly (double T, double V)[] Eudc =
        [(0, 0), (20, 0), (25, 15), (27, 15), (36, 35), (38, 35), (46, 50), (48, 50), (61, 70), (111, 70), (119, 50), (188, 50), (201, 70), (251, 70), (286, 100), (316, 100), (336, 120), (346, 120), (362, 80), (370, 50), (380, 0), (400, 0)];

    /// <summary>European urban cycle, 195 s.</summary>
    public static DriveCycle Urban { get; } = Join("ECE-15", Ece15);

    /// <summary>Extra-urban cycle, 400 s, up to 120 km/h.</summary>
    public static DriveCycle ExtraUrban { get; } = Join("EUDC", Eudc);

    /// <summary>New European Driving Cycle: four urban cycles and one extra-urban cycle, 1180 s and about 11 km.</summary>
    public static DriveCycle Nedc { get; } = Join("NEDC", Ece15, Ece15, Ece15, Ece15, Eudc);

    /// <summary>Stop-and-go traffic with random stops, similar to a congested Indonesian city centre.</summary>
    public static DriveCycle Congested(double duration = 900, int seed = 7)
    {
        var random = new Random(seed);
        var points = new List<(double T, double V)> { (0, 0) };
        double t = 0;
        while (t < duration)
        {
            double idle = 5 + random.NextDouble() * 35, peak = 8 + random.NextDouble() * 34, ramp = peak / 3.6 / (0.7 + random.NextDouble() * 0.6);
            double hold = 4 + random.NextDouble() * 22, brake = peak / 3.6 / (0.8 + random.NextDouble() * 0.9);
            points.Add((t += idle, 0));
            points.Add((t += ramp, peak));
            points.Add((t += hold, peak * (0.8 + random.NextDouble() * 0.2)));
            points.Add((t += brake, 0));
        }
        return Join("Congested city", [.. points]);
    }

    public static IReadOnlyList<DriveCycle> All { get; } = [Urban, ExtraUrban, Nedc, Congested()];

    private static DriveCycle Join(string name, params (double T, double V)[][] parts)
    {
        var (t, v) = (new List<double>(), new List<double>());
        double offset = 0;
        foreach (var part in parts)
        {
            foreach (var p in part)
            {
                if (t.Count > 0 && offset + p.T <= t[^1]) continue;
                t.Add(offset + p.T);
                v.Add(p.V);
            }
            offset += part[^1].T;
        }
        return new(name, [.. t], [.. v]);
    }
}

/// <summary>Speed controller with a one-second preview, used to follow a cycle or hold a speed.</summary>
public sealed class SpeedFollowingDriver(Func<double, double> targetSpeed, double massKg, double maxForceN, double maxBrakeForceN) : IDriver
{
    private double _integral;

    public DriverInputs Drive(in VehicleMotion m, double dt)
    {
        const double preview = 0.6;
        double target = targetSpeed(m.Time), feedForward = (targetSpeed(m.Time + preview) - target) / preview;
        double error = target - m.Speed;
        _integral = Math.Clamp(_integral + error * dt, -4, 4);
        if (target < 0.05 && m.Speed < 0.3)
        {
            _integral = 0;
            return new(0, 0.3, 0);
        }
        double force = massKg * (feedForward + 1.2 * error + 0.25 * _integral) + 0.35 * m.Speed * m.Speed;
        return force >= 0 ? new(Math.Clamp(force / maxForceN, 0, 1), 0, 0) : new(0, Math.Clamp(-force / maxBrakeForceN, 0, 1), 0);
    }
}

/// <summary>Full throttle until a target speed, then an optional full stop.</summary>
public sealed class AccelerateThenBrakeDriver(double targetSpeed, bool brake = true) : IDriver
{
    private bool _braking;

    public DriverInputs Drive(in VehicleMotion m, double dt)
    {
        _braking |= m.Speed >= targetSpeed;
        return !_braking ? new(1, 0, 0) : brake ? new(0, 1, 0) : default;
    }
}

/// <summary>Follows a lateral path with look-ahead steering while holding speed.</summary>
public sealed class PathFollowingDriver(Func<double, double> lateralPath, double speed, double wheelbase) : IDriver
{
    private double _integral;

    public DriverInputs Drive(in VehicleMotion m, double dt)
    {
        double look = Math.Max(4, 0.65 * m.Speed);
        double dx = look, dy = lateralPath(m.X + look) - m.Y;
        double alpha = Math.Atan2(dy, dx) - m.Heading;
        double steer = Math.Atan2(2 * wheelbase * Math.Sin(alpha), look) * (1 + m.Speed * m.Speed * 0.0022); // understeer compensation
        double error = speed - m.Speed;
        _integral = Math.Clamp(_integral + error * dt, -5, 5);
        double pedal = 0.25 * error + 0.05 * _integral + 0.05;
        return new(Math.Clamp(pedal, 0, 1), Math.Clamp(-pedal - 0.1, 0, 1), Math.Clamp(steer, -0.55, 0.55));
    }
}

/// <summary>Replays fixed inputs as a function of time.</summary>
public sealed class OpenLoopDriver(Func<double, DriverInputs> inputs) : IDriver
{
    public DriverInputs Drive(in VehicleMotion m, double dt) => inputs(m.Time);
}

/// <summary>Everything needed to repeat a simulation.</summary>
public sealed record VehicleScenario
{
    public required string Name { get; init; }
    public required VehicleDefinition Vehicle { get; init; }
    public required TimeSpan Duration { get; init; }

    /// <summary>Creates a fresh driver, because drivers keep controller state.</summary>
    public required Func<IDriver> Driver { get; init; }

    public double InitialSpeedKph { get; init; }
    public double PayloadKg { get; init; } = 75;
    public IRoad Road { get; init; } = new FlatRoad();
    public double HeadwindMs { get; init; }
    public double AmbientC { get; init; } = 28;
    public double InitialSoc { get; init; } = 0.9;
    public double StepSeconds { get; init; } = 0.01;

    /// <summary>Interval between recorded samples.</summary>
    public double RecordSeconds { get; init; } = 0.1;

    /// <summary>Stops early, for example when the vehicle has come to rest.</summary>
    public Func<VehicleMotion, bool>? StopWhen { get; init; }

    public double TotalMassKg => Vehicle.Mass.Curb.Kilograms + PayloadKg;

    /// <summary>Follows a drive cycle.</summary>
    public static VehicleScenario FollowCycle(VehicleDefinition vehicle, DriveCycle cycle, double payloadKg = 75) => new()
    {
        Name = $"{vehicle.Model} – {cycle.Name}", Vehicle = vehicle, PayloadKg = payloadKg,
        Duration = TimeSpan.FromSeconds(cycle.Duration), StepSeconds = 0.05, RecordSeconds = 0.5,
        Driver = () => FollowSpeed(vehicle, payloadKg, cycle.SpeedAt),
    };

    /// <summary>Holds a constant speed.</summary>
    public static VehicleScenario Cruise(VehicleDefinition vehicle, double speedKph, double seconds = 120) => new()
    {
        Name = $"{vehicle.Model} – {speedKph:0} km/h", Vehicle = vehicle, Duration = TimeSpan.FromSeconds(seconds), InitialSpeedKph = speedKph,
        Driver = () => FollowSpeed(vehicle, 75, _ => speedKph / 3.6),
    };

    /// <summary>Full-throttle start to a target speed followed by an emergency stop.</summary>
    public static VehicleScenario AccelerationAndBraking(VehicleDefinition vehicle, double targetKph = 100) => new()
    {
        Name = $"{vehicle.Model} – 0–{targetKph:0}–0 km/h", Vehicle = vehicle, Duration = TimeSpan.FromSeconds(120), StepSeconds = 0.005, RecordSeconds = 0.05,
        Driver = () => new AccelerateThenBrakeDriver((targetKph + 1) / 3.6) /* passes the target, so both crossings are recorded */,
        StopWhen = m => m.Time > 1 && m.Speed < 0.02,
    };

    /// <summary>ISO 3888-1 style double lane change.</summary>
    public static VehicleScenario DoubleLaneChange(VehicleDefinition vehicle, double speedKph = 80, double friction = 1.0) => new()
    {
        Name = $"{vehicle.Model} – lane change at {speedKph:0} km/h", Vehicle = vehicle, InitialSpeedKph = speedKph, StepSeconds = 0.002, RecordSeconds = 0.02,
        Duration = TimeSpan.FromSeconds(200 / (speedKph / 3.6)), Road = new FlatRoad(friction),
        Driver = () => new PathFollowingDriver(LaneChangePath, speedKph / 3.6, vehicle.Dimensions.Wheelbase.Meters),
    };

    /// <summary>Lateral target of the lane change: 3.5 m left between 45 m and 100 m, then back.</summary>
    public static double LaneChangePath(double x) => 3.5 * (Smooth((x - 45) / 30) - Smooth((x - 100) / 25));

    private static double Smooth(double u) { u = Math.Clamp(u, 0, 1); return u * u * (3 - 2 * u); }

    private static SpeedFollowingDriver FollowSpeed(VehicleDefinition v, double payload, Func<double, double> speed)
    {
        double mass = v.Mass.Curb.Kilograms + payload;
        // The pedal is scaled to the force available at low speed, so it behaves the same for every vehicle.
        double force = Math.Min(new Powertrain.GearingAnalysis(v).Gears().Max(g => g.PeakTractiveForceN), v.Tires.PeakFriction * mass * Physics.Gravity);
        return new(speed, mass, force, v.Tires.PeakFriction * mass * Physics.Gravity);
    }
}
