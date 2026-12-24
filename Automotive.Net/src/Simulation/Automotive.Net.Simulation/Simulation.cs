using System.Collections.Concurrent;
using Automotive.Net.Core;
using Automotive.Net.Core.Events;
using Automotive.Net.Engine;
using Automotive.Net.EV;
using Automotive.Net.Powertrain;
using Automotive.Net.Signals;
using Automotive.Net.Units;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Simulation;

/// <summary>Names of the signals every engine records.</summary>
public static class SimulationSignals
{
    public const string Speed = "speed", Acceleration = "acceleration", LateralAcceleration = "lateral_acceleration", YawRate = "yaw_rate",
        X = "x", Y = "y", Heading = "heading", Distance = "distance", Steering = "steering", Throttle = "throttle", Brake = "brake",
        EngineRpm = "engine_rpm", EngineTorque = "engine_torque", Gear = "gear", FuelUsed = "fuel_used", MotorTorque = "motor_torque",
        Soc = "soc", BatteryPower = "battery_power", BatteryTemperature = "battery_temperature", TractivePower = "tractive_power";
}

/// <summary>One engineering result with its unit.</summary>
public sealed record Metric(string Name, double Value, string Unit)
{
    public override string ToString() => $"{Name}: {Value:0.###} {Unit}".TrimEnd();
}

public enum SimulationStatus { Completed, StoppedByCondition, Failed }

/// <summary>Recorded signals and metrics of a run.</summary>
public sealed record SimulationResult
{
    public required string RunId { get; init; }
    public required string ScenarioName { get; init; }
    public required string VehicleId { get; init; }
    public required string Engine { get; init; }
    public required SimulationStatus Status { get; init; }
    public required MeasurementSet Signals { get; init; }
    public IReadOnlyList<Metric> Metrics { get; init; } = [];
    public string? Error { get; init; }

    /// <summary>Value of a metric, or null when the scenario did not produce it.</summary>
    public double? this[string metric] => Metrics.FirstOrDefault(m => m.Name == metric)?.Value;
}

/// <summary>A physics engine. The managed engine is built in; Chrono.Net is available as an adapter.</summary>
public interface IVehicleDynamicsEngine
{
    string Name { get; }
    bool IsAvailable { get; }

    /// <summary>Runs a scenario. Implementations only record signals; metrics are added by the runner.</summary>
    SimulationResult Run(VehicleScenario scenario, CancellationToken cancellationToken = default);
}

/// <summary>
/// Built-in engine: longitudinal dynamics with powertrain, battery and fuel, combined with a dynamic single-track
/// (bicycle) model with saturating tyres. Runs on every platform, thousands of times faster than real time.
/// </summary>
public sealed class ManagedVehicleEngine : IVehicleDynamicsEngine
{
    public string Name => "managed";
    public bool IsAvailable => true;

    public SimulationResult Run(VehicleScenario s, CancellationToken cancellationToken = default)
    {
        VehicleDefinitionValidator.Instance.Validate(s.Vehicle).ThrowIfInvalid();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(s.StepSeconds);
        var v = s.Vehicle;
        double m = s.TotalMassKg, l = v.Dimensions.Wheelbase.Meters, b = l * v.Mass.FrontWeightFraction, a = l - b;
        double hcg = v.Mass.CenterOfGravityHeight.Meters, r = v.Tires.RollingRadius.Meters, iz = m * a * b * 1.05;
        double finalDrive = v.Transmission.FinalDrive, eta = v.Transmission.Efficiency, dt = s.StepSeconds;
        var engine = v.Engine is null ? null : new EnginePerformance(v.Engine);
        var drive = v.Motor is null ? null : new ElectricDrive(v.Motor);
        var battery = v.Battery is null ? null : new BatteryPack(v.Battery, v.Powertrain == PowertrainKind.Hybrid ? Math.Min(s.InitialSoc, 0.6) : s.InitialSoc, s.AmbientC);
        var hybrid = v.Powertrain == PowertrainKind.Hybrid ? new HybridEnergyManager(v) : null;
        var shift = new ShiftSchedule(v);
        var driver = s.Driver();
        var log = new Recorder(v, (int)(s.Duration.TotalSeconds / s.RecordSeconds) + 2);

        double x = 0, y = 0, heading = 0, u = s.InitialSpeedKph / 3.6, lateral = 0, yaw = 0, distance = 0, fuel = 0, ax = 0, t = 0, nextRecord = 0;
        double equivalentMass = m * 1.04, throttle = 0;
        for (int i = 0; i < 60; i++) shift.Update(u, 0.2); // settle in the right gear for a rolling start
        var status = SimulationStatus.Completed;
        int steps = (int)Math.Round(s.Duration.TotalSeconds / dt);
        for (int i = 0; i <= steps; i++)
        {
            if ((i & 0x3FF) == 0) cancellationToken.ThrowIfCancellationRequested();
            t = i * dt;
            var motion = new VehicleMotion(t, x, y, heading, u, distance);
            var input = driver.Drive(motion, dt);
            throttle += (Math.Clamp(input.Throttle, 0, 1) - throttle) * Math.Min(1, dt / 0.12); // actuator lag
            double brake = Math.Clamp(input.Brake, 0, 1), grade = s.Road.GradeAt(distance);
            double mu = v.Tires.PeakFriction * s.Road.FrictionAt(distance), weight = m * Physics.Gravity;

            // Axle loads with longitudinal load transfer.
            double transfer = m * ax * hcg / l, frontLoad = Math.Max(0, weight * b / l - transfer), rearLoad = Math.Max(0, weight * a / l + transfer);
            double drivenLoad = v.Transmission.Driven switch { DrivenAxle.Front => frontLoad, DrivenAxle.Rear => rearLoad, _ => weight };

            int gear = shift.Update(u, throttle);
            double ratio = v.Transmission.GearRatios[gear - 1] * finalDrive, wheelOmega = u / r;
            double engineRpm = 0, engineTorque = 0, motorTorque = 0, wheelTorque = 0, dcPower = v.AccessoryLoadWatts;

            double motorOmega = wheelOmega * finalDrive * (hybrid is null ? v.Transmission.GearRatios[0] : 2.0);
            if (engine is not null)
            {
                double idle = v.Engine!.IdleRpm, locked = wheelOmega * ratio * 30 / Math.PI;
                engineRpm = Math.Clamp(Math.Max(locked, idle + (gear == 1 ? throttle * 0.30 * (v.Engine.MaxRpm - idle) : 0)), idle, v.Engine.MaxRpm);
                double available = engine.MaxTorque(engineRpm);
                if (hybrid is null)
                {
                    engineTorque = throttle > 0.01 || locked < idle * 1.1 ? throttle * available : -engine.FrictionTorque(engineRpm);
                    if (brake > 0 && locked < idle * 1.1) engineTorque = 0;
                    fuel += engine.FuelFlow(engineRpm, Math.Max(engineTorque, locked < idle * 1.1 ? 0 : engineTorque)) * dt;
                    wheelTorque = engineTorque * ratio * (engineTorque > 0 ? eta : 1 / eta);
                }
                else
                {
                    double demand = throttle * (available * engineRpm * Math.PI / 30 + Math.Min(v.Motor!.PeakPower.Watts, v.Battery!.MaxDischarge.Watts));
                    var split = hybrid.Split(demand, engineRpm, battery!.State.Soc);
                    if (split.EngineWatts > 1)
                    {
                        engineTorque = split.EngineWatts / (engineRpm * Math.PI / 30);
                        fuel += engine.FuelFlow(engineRpm, engineTorque) * dt;
                    }
                    else engineRpm = 0;
                    double omega = Math.Max(motorOmega, 5), limit = drive!.MaxTorque(omega);
                    motorTorque = Math.Clamp(split.MotorWatts / omega, -limit, limit);
                    wheelTorque = (engineTorque * ratio + motorTorque * 2.0 * finalDrive) * eta;
                }
            }
            else
            {
                motorTorque = throttle * Math.Min(drive!.MaxTorque(motorOmega), v.Battery!.MaxDischarge.Watts * 0.95 / Math.Max(1, motorOmega));
                wheelTorque = motorTorque * finalDrive * v.Transmission.GearRatios[0] * eta;
            }

            // Regenerative braking takes the first part of the pedal; friction brakes add the rest.
            double frictionBrake = brake * mu * weight;
            if (brake > 0 && drive is not null && battery!.State.Soc < 0.98 && u > 1.5)
            {
                double reduction = finalDrive * (hybrid is null ? v.Transmission.GearRatios[0] : 2.0);
                double chargeForce = v.Battery!.MaxCharge.Watts / Math.Max(u, 1), motorForce = drive.MaxTorque(motorOmega) * reduction / r;
                double regen = Math.Min(Math.Min(frictionBrake, 0.25 * weight), Math.Min(chargeForce, motorForce)) * Math.Clamp((u - 1.5) / 2, 0, 1);
                motorTorque = -regen * r / reduction * eta;
                wheelTorque = Math.Min(wheelTorque, 0) - regen * r;
                frictionBrake -= regen;
            }

            // Tyre limits: the driven axle carries traction, both axles carry braking.
            double tractive = Math.Clamp(wheelTorque / r, -mu * drivenLoad, mu * drivenLoad);
            double longitudinal = Math.Max(tractive - frictionBrake, -mu * weight);
            double resist = RoadLoad.Aerodynamic(v, u, s.HeadwindMs) + (u > 0.01 ? RoadLoad.Rolling(v, m, u, grade) : 0) + RoadLoad.Grade(m, grade);
            double force = longitudinal - resist;
            if (u <= 0.01 && brake > 0 && force < 0) force = 0; // brakes hold the vehicle

            // Lateral dynamics with saturating tyres; combined slip through the friction ellipse.
            double delta = input.Steering, fyf = 0, fyr = 0;
            if (u > 1 && (delta != 0 || lateral != 0 || yaw != 0))
            {
                double use = Math.Min(0.98, Math.Abs(longitudinal) / (mu * weight)), grip = mu * Math.Sqrt(1 - use * use);
                fyf = Saturate(v.Tires.CorneringStiffness * frontLoad * (delta - Math.Atan2(lateral + a * yaw, u)), grip * frontLoad);
                fyr = Saturate(-v.Tires.CorneringStiffness * rearLoad * Math.Atan2(lateral - b * yaw, u), grip * rearLoad);
                lateral += ((fyf * Math.Cos(delta) + fyr) / m - u * yaw) * dt;
                yaw += (a * fyf * Math.Cos(delta) - b * fyr) / iz * dt;
                force -= fyf * Math.Sin(delta);
            }
            else (lateral, yaw) = (0, 0);

            if (battery is not null)
            {
                if (drive is not null && motorTorque != 0) dcPower += drive.DcPower(motorOmega, motorTorque);
                battery.Step(dcPower, dt, s.AmbientC);
            }

            bool stop = s.StopWhen?.Invoke(motion) == true;
            if (stop || t + 1e-9 >= nextRecord) // the final state is always recorded
            {
                log.Write(t, u, ax, (fyf + fyr) / m, yaw, x, y, heading, distance, delta, throttle, brake, engineRpm, engineTorque, gear, fuel, motorTorque, battery, dcPower, tractive * u);
                nextRecord += s.RecordSeconds;
            }
            if (stop) { status = SimulationStatus.StoppedByCondition; break; }

            double old = u;
            u = Math.Max(0, u + force / equivalentMass * dt);
            ax = (u - old) / dt;
            double mean = (u + old) / 2;
            x += (mean * Math.Cos(heading) - lateral * Math.Sin(heading)) * dt;
            y += (mean * Math.Sin(heading) + lateral * Math.Cos(heading)) * dt;
            heading += yaw * dt;
            distance += mean * dt;
        }
        return new()
        {
            RunId = Guid.CreateVersion7().ToString("N"), ScenarioName = s.Name, VehicleId = v.Id, Engine = Name, Status = status, Signals = log.Set,
        };
    }

    private static double Saturate(double linear, double limit) => limit <= 0 ? 0 : limit * Math.Tanh(linear / limit);

    private sealed class Recorder
    {
        private readonly TimeSeries[] _common, _engine = [], _electric = [];

        public Recorder(VehicleDefinition v, int capacity)
        {
            _common = [Add(SimulationSignals.Speed, "km/h"), Add(SimulationSignals.Acceleration, "m/s2"), Add(SimulationSignals.LateralAcceleration, "m/s2"),
                Add(SimulationSignals.YawRate, "rad/s"), Add(SimulationSignals.X, "m"), Add(SimulationSignals.Y, "m"), Add(SimulationSignals.Heading, "rad"),
                Add(SimulationSignals.Distance, "m"), Add(SimulationSignals.Steering, "rad"), Add(SimulationSignals.Throttle, "-"), Add(SimulationSignals.Brake, "-"),
                Add(SimulationSignals.TractivePower, "kW")];
            if (v.Engine is not null && v.Powertrain != PowertrainKind.BatteryElectric)
                _engine = [Add(SimulationSignals.EngineRpm, "rpm"), Add(SimulationSignals.EngineTorque, "Nm"), Add(SimulationSignals.Gear, "-"), Add(SimulationSignals.FuelUsed, "g")];
            if (v.Battery is not null)
                _electric = [Add(SimulationSignals.MotorTorque, "Nm"), Add(SimulationSignals.Soc, "-"), Add(SimulationSignals.BatteryPower, "kW"), Add(SimulationSignals.BatteryTemperature, "degC")];

            TimeSeries Add(string name, string unit) => Set.Add(new(name, unit), capacity);
        }

        public MeasurementSet Set { get; } = new();

        public void Write(double t, double u, double ax, double ay, double yaw, double x, double y, double heading, double distance, double steer, double throttle, double brake,
            double rpm, double torque, int gear, double fuel, double motorTorque, BatteryPack? battery, double dcPower, double tractivePower)
        {
            Put(_common, t, [u * 3.6, ax, ay, yaw, x, y, heading, distance, steer, throttle, brake, tractivePower / 1000]);
            if (_engine.Length > 0) Put(_engine, t, [rpm, torque, gear, fuel * 1000]);
            if (battery is not null) Put(_electric, t, [motorTorque, battery.State.Soc, dcPower / 1000, battery.State.TemperatureC]);
        }

        private static void Put(TimeSeries[] series, double t, ReadOnlySpan<double> values)
        {
            for (int i = 0; i < series.Length; i++) series[i].Append(t, values[i]);
        }
    }
}

/// <summary>Turns recorded signals into engineering metrics.</summary>
public static class SimulationAnalyzer
{
    public const string TopSpeed = "Top speed", DistanceKm = "Distance", ZeroToHundred = "0-100 km/h", BrakingDistance = "Braking distance 100-0",
        FuelConsumption = "Fuel consumption", Co2 = "CO2", EnergyConsumption = "Energy consumption", FinalSoc = "Final SOC", PeakLateral = "Peak lateral acceleration", MaxPathError = "Largest path error";

    public static IReadOnlyList<Metric> Analyze(VehicleScenario scenario, MeasurementSet signals)
    {
        var metrics = new List<Metric>();
        var speed = signals[SimulationSignals.Speed];
        var distance = signals[SimulationSignals.Distance];
        double km = distance.Last / 1000;
        metrics.Add(new(TopSpeed, speed.Statistics().Max, "km/h"));
        metrics.Add(new(DistanceKm, km, "km"));
        metrics.Add(new("Average speed", speed.Duration > 0 ? km / speed.Duration * 3600 : 0, "km/h"));
        metrics.Add(new("Peak acceleration", signals[SimulationSignals.Acceleration].Statistics().Max, "m/s2"));
        metrics.Add(new("Peak deceleration", -signals[SimulationSignals.Acceleration].Statistics().Min, "m/s2"));

        double? at100 = CrossUp(speed, 100);
        if (speed.Values[0] < 1 && at100 is { } t100) metrics.Add(new(ZeroToHundred, t100, "s"));
        if (CrossDown(speed, 100) is { } start && speed.Last < 1) metrics.Add(new(BrakingDistance, distance.Last - distance.At(start), "m"));

        if (scenario.Vehicle.Engine is { } engine && signals.TryGet(SimulationSignals.FuelUsed, out var fuel) && km > 0.05)
        {
            var properties = FuelProperties.Of(engine.Fuel);
            double kg = fuel!.Last / 1000;
            metrics.Add(new(FuelConsumption, kg / properties.DensityKgPerLiter / km * 100, "L/100km"));
            metrics.Add(new(Co2, kg * properties.CarbonKgPerKg * 1000 / km, "g/km"));
        }
        if (signals.TryGet(SimulationSignals.Soc, out var soc))
        {
            if (km > 0.05) metrics.Add(new(EnergyConsumption, signals[SimulationSignals.BatteryPower].Integrate() / 3600 / km * 100, "kWh/100km"));
            metrics.Add(new(FinalSoc, soc!.Last * 100, "%"));
        }
        double lateral = signals[SimulationSignals.LateralAcceleration].Values.ToArray().Max(Math.Abs);
        if (lateral > 0.1)
        {
            metrics.Add(new(PeakLateral, lateral, "m/s2"));
            var (x, y) = (signals[SimulationSignals.X], signals[SimulationSignals.Y]);
            double error = 0;
            for (int i = 0; i < x.Count; i++) error = Math.Max(error, Math.Abs(y.Values[i] - VehicleScenario.LaneChangePath(x.Values[i])));
            metrics.Add(new(MaxPathError, error, "m"));
        }
        return metrics;
    }

    private static double? CrossUp(TimeSeries s, double level)
    {
        for (int i = 1; i < s.Count; i++)
            if (s.Values[i - 1] < level && s.Values[i] >= level) return Interpolate(s, i, level);
        return null;
    }

    private static double? CrossDown(TimeSeries s, double level)
    {
        for (int i = s.Count - 1; i > 0; i--)
            if (s.Values[i - 1] >= level && s.Values[i] < level) return Interpolate(s, i, level);
        return null;
    }

    private static double Interpolate(TimeSeries s, int i, double level) =>
        s.Times[i - 1] + (s.Times[i] - s.Times[i - 1]) * (level - s.Values[i - 1]) / (s.Values[i] - s.Values[i - 1]);
}

/// <summary>Runs scenarios on an engine, computes metrics and announces the result.</summary>
public sealed class SimulationRunner(IVehicleDynamicsEngine? engine = null, IEventBus? events = null)
{
    private readonly IVehicleDynamicsEngine _engine = engine ?? new ManagedVehicleEngine();

    public async Task<SimulationResult> RunAsync(VehicleScenario scenario, CancellationToken cancellationToken = default)
    {
        var result = await Task.Run(() => Run(scenario, cancellationToken), cancellationToken).ConfigureAwait(false);
        if (events is not null)
            await events.PublishAsync(new SimulationCompleted(result.RunId, result.VehicleId, result.Engine, result.Status != SimulationStatus.Failed), cancellationToken).ConfigureAwait(false);
        return result;
    }

    public SimulationResult Run(VehicleScenario scenario, CancellationToken cancellationToken = default)
    {
        var result = _engine.Run(scenario, cancellationToken);
        return result.Status == SimulationStatus.Failed ? result : result with { Metrics = SimulationAnalyzer.Analyze(scenario, result.Signals) };
    }
}

/// <summary>One point of a parameter sweep.</summary>
public sealed record SweepPoint(double Value, SimulationResult Result);

/// <summary>Batch runs and comparison.</summary>
public static class SimulationBatch
{
    /// <summary>Runs one scenario per parameter value in parallel and returns the results in input order.</summary>
    public static IReadOnlyList<SweepPoint> Sweep(IReadOnlyList<double> values, Func<double, VehicleScenario> scenario, IVehicleDynamicsEngine? engine = null, CancellationToken cancellationToken = default)
    {
        var runner = new SimulationRunner(engine);
        var results = new SweepPoint[values.Count];
        Parallel.For(0, values.Count, new ParallelOptions { CancellationToken = cancellationToken },
            i => results[i] = new(values[i], runner.Run(scenario(values[i]), cancellationToken)));
        return results;
    }

    /// <summary>Difference of each shared metric, second minus first, in absolute and relative terms.</summary>
    public static IReadOnlyList<(string Metric, string Unit, double First, double Second, double ChangePercent)> Compare(SimulationResult first, SimulationResult second) =>
        [.. first.Metrics.Join(second.Metrics, m => m.Name, m => m.Name, (p, q) =>
            (p.Name, p.Unit, p.Value, q.Value, p.Value == 0 ? 0 : (q.Value - p.Value) / Math.Abs(p.Value) * 100))];
}

/// <summary>Checks a simulation against measured data.</summary>
public sealed record ValidationReport(string Signal, double Rmse, double MaxError, double Correlation)
{
    public static ValidationReport Compare(TimeSeries simulated, TimeSeries measured)
    {
        int n = measured.Count;
        if (n < 2) throw new ArgumentException("The measurement needs at least two samples.", nameof(measured));
        double sum = 0, max = 0, sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0;
        for (int i = 0; i < n; i++)
        {
            double x = simulated.At(measured.Times[i]), y = measured.Values[i], e = x - y;
            sum += e * e;
            max = Math.Max(max, Math.Abs(e));
            sx += x; sy += y; sxx += x * x; syy += y * y; sxy += x * y;
        }
        double spread = Math.Sqrt((n * sxx - sx * sx) * (n * syy - sy * sy));
        return new(measured.Definition.Name, Math.Sqrt(sum / n), max, spread > 0 ? (n * sxy - sx * sy) / spread : double.NaN);
    }
}
