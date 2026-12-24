using Automotive.Net.Engine;
using Automotive.Net.Units;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Powertrain;

/// <summary>Resistance forces on a vehicle, in newtons.</summary>
public static class RoadLoad
{
    public const double AirDensity = 1.184; // 25 °C, sea level

    public static double Aerodynamic(VehicleDefinition v, double speed, double headwind = 0)
    {
        double relative = speed + headwind;
        return 0.5 * AirDensity * v.Aero.DragCoefficient * v.Aero.FrontalArea.SquareMeters * relative * Math.Abs(relative);
    }

    /// <summary>Rolling resistance with a mild speed dependence.</summary>
    public static double Rolling(VehicleDefinition v, double massKg, double speed, double grade = 0) =>
        v.Tires.RollingResistance * (1 + speed * speed / 6000) * massKg * Physics.Gravity * Math.Cos(Math.Atan(grade));

    public static double Grade(double massKg, double grade) => massKg * Physics.Gravity * Math.Sin(Math.Atan(grade));

    public static double Total(VehicleDefinition v, double massKg, double speed, double grade = 0, double headwind = 0) =>
        Aerodynamic(v, speed, headwind) + Rolling(v, massKg, speed, grade) + Grade(massKg, grade);
}

/// <summary>What one gear can do.</summary>
public sealed record GearAnalysis(int Gear, double OverallRatio, double SpeedAtRedlineKph, double KphPer1000Rpm, double PeakTractiveForceN, double MaxGradePercent);

/// <summary>Gear ratios, traction and top speed.</summary>
public sealed class GearingAnalysis
{
    private readonly VehicleDefinition _vehicle;
    private readonly Func<double, double> _maxTorque;
    private readonly double _maxRpm;

    public GearingAnalysis(VehicleDefinition vehicle)
    {
        _vehicle = vehicle;
        if (vehicle.Engine is { } e)
        {
            var performance = new EnginePerformance(e);
            (_maxTorque, _maxRpm) = (performance.MaxTorque, e.MaxRpm);
        }
        else
        {
            var m = vehicle.Motor!;
            (_maxTorque, _maxRpm) = (rpm => rpm > m.MaxSpeed.RevolutionsPerMinute ? 0 : Math.Min(m.PeakTorque.NewtonMeters, m.PeakPower.Watts / Math.Max(1, rpm * Math.PI / 30)), m.MaxSpeed.RevolutionsPerMinute);
        }
    }

    public IReadOnlyList<GearAnalysis> Gears()
    {
        double r = _vehicle.Tires.RollingRadius.Meters, weight = _vehicle.Mass.Curb.Weight().Newtons;
        return [.. _vehicle.Transmission.GearRatios.Select((ratio, i) =>
        {
            double overall = ratio * _vehicle.Transmission.FinalDrive;
            double force = Enumerable.Range(0, 60).Max(k => TractiveForce(i + 1, SpeedAt(i + 1, _maxRpm * (k + 1) / 60)));
            double usable = Math.Min(force, TractionLimit(_vehicle));
            double sine = Math.Clamp(usable / weight - _vehicle.Tires.RollingResistance, 0, 0.99);
            return new GearAnalysis(i + 1, overall, SpeedAt(i + 1, _maxRpm) * 3.6, 1000 * Math.PI / 30 / overall * r * 3.6, force, 100 * Math.Tan(Math.Asin(sine)));
        })];
    }

    public double RpmAt(int gear, double speed) => speed / _vehicle.Tires.RollingRadius.Meters * Ratio(gear) * 30 / Math.PI;
    public double SpeedAt(int gear, double rpm) => rpm * Math.PI / 30 / Ratio(gear) * _vehicle.Tires.RollingRadius.Meters;

    /// <summary>Full-load force at the wheels, in newtons.</summary>
    public double TractiveForce(int gear, double speed) =>
        _maxTorque(RpmAt(gear, speed)) * Ratio(gear) * _vehicle.Transmission.Efficiency / _vehicle.Tires.RollingRadius.Meters;

    /// <summary>Highest steady speed on level road.</summary>
    public (Speed Speed, int Gear) TopSpeed()
    {
        double best = 0;
        int gear = 1;
        for (int g = 1; g <= _vehicle.Transmission.GearRatios.Count; g++)
            for (double v = 1; v < 120; v += 0.05)
                if (TractiveForce(g, v) >= RoadLoad.Total(_vehicle, _vehicle.Mass.Curb.Kilograms, v) && v > best) (best, gear) = (v, g);
        return (new(best), gear);
    }

    /// <summary>Largest drive force the driven tyres can carry, ignoring load transfer.</summary>
    public static double TractionLimit(VehicleDefinition v) => v.Tires.PeakFriction * v.Mass.Curb.Weight().Newtons * v.Transmission.Driven switch
    {
        DrivenAxle.Front => v.Mass.FrontWeightFraction,
        DrivenAxle.Rear => 1 - v.Mass.FrontWeightFraction,
        _ => 1,
    };

    private double Ratio(int gear) => _vehicle.Transmission.GearRatios[gear - 1] * _vehicle.Transmission.FinalDrive;
}

/// <summary>Automatic gear choice with hysteresis.</summary>
public sealed class ShiftSchedule(VehicleDefinition vehicle)
{
    private readonly double _idle = vehicle.Engine?.IdleRpm ?? 0, _max = vehicle.Engine?.MaxRpm ?? double.MaxValue;

    public int Gear { get; private set; } = 1;

    /// <summary>Updates the gear from vehicle speed (m/s) and driver demand (0–1).</summary>
    public int Update(double speed, double demand)
    {
        int count = vehicle.Transmission.GearRatios.Count;
        if (count == 1) return Gear;
        double up = _idle + (_max - _idle) * (0.24 + 0.71 * Math.Pow(Math.Clamp(demand, 0, 1), 1.5));
        double down = _idle + (_max - _idle) * (0.06 + 0.40 * Math.Pow(Math.Clamp(demand, 0, 1), 1.5));
        if (Gear < count && Rpm(Gear) > up) Gear++;
        // Only shift down when the lower gear stays below its own upshift point; otherwise the gearbox would hunt.
        else if (Gear > 1 && Rpm(Gear) < down && Rpm(Gear - 1) < up * 0.97) Gear--;
        return Gear;

        double Rpm(int g) => speed / vehicle.Tires.RollingRadius.Meters * vehicle.Transmission.GearRatios[g - 1] * vehicle.Transmission.FinalDrive * 30 / Math.PI;
    }
}

public enum HybridMode { ElectricOnly, EngineOnly, Blended, Charging, Regeneration }

/// <summary>Power split decided by the energy manager, in watts at the gearbox input. Positive motor power drives.</summary>
public readonly record struct PowerSplit(HybridMode Mode, double EngineWatts, double MotorWatts);

/// <summary>
/// Equivalent consumption minimisation (ECMS): each step picks the split with the lowest fuel plus
/// fuel-equivalent battery power. The equivalence factor rises when the battery is low.
/// </summary>
public sealed class HybridEnergyManager
{
    private readonly EnginePerformance _engine;
    private readonly double _motorLimit, _chargeLimit, _targetSoc, _motorEfficiency;

    public HybridEnergyManager(VehicleDefinition vehicle, double targetSoc = 0.55)
    {
        if (vehicle.Powertrain != PowertrainKind.Hybrid) throw new ArgumentException("The vehicle is not a hybrid.", nameof(vehicle));
        _engine = new(vehicle.Engine!);
        _motorLimit = Math.Min(vehicle.Motor!.PeakPower.Watts, vehicle.Battery!.MaxDischarge.Watts);
        _chargeLimit = vehicle.Battery.MaxCharge.Watts;
        _targetSoc = targetSoc;
        _motorEfficiency = vehicle.Motor.PeakEfficiency * 0.94;
    }

    public PowerSplit Split(double demandWatts, double engineRpm, double soc)
    {
        if (demandWatts <= 0)
            return new(HybridMode.Regeneration, 0, soc >= 0.95 ? 0 : Math.Max(demandWatts, -_chargeLimit));

        double engineMax = engineRpm < _engine.Spec.IdleRpm ? 0 : _engine.MaxTorque(engineRpm) * engineRpm * Math.PI / 30;
        double equivalence = 2.7 * (1 + 200 * Math.Pow(_targetSoc - soc, 3) + 0.8 * (_targetSoc - soc));
        double motorMax = soc <= 0.2 ? 0 : _motorLimit, motorMin = soc >= 0.85 ? 0 : -_chargeLimit;
        double best = double.PositiveInfinity;
        PowerSplit split = new(HybridMode.Blended, Math.Min(demandWatts, engineMax), Math.Min(motorMax, Math.Max(0, demandWatts - engineMax)));
        const int steps = 24;
        for (int i = 0; i <= steps; i++)
        {
            double motor = motorMin + (motorMax - motorMin) * i / steps;
            Try(motor);
        }
        Try(Math.Min(demandWatts, motorMax));
        Try(0);
        return split;

        void Try(double motor)
        {
            double engine = demandWatts - motor;
            if (engine < -1e-6 || engine > engineMax + 1e-6) return;
            engine = Math.Max(0, engine);
            // The engine shuts off completely when it is not needed.
            double fuel = engine < 1 ? 0 : _engine.FuelFlow(engineRpm, engine / (engineRpm * Math.PI / 30)) * _engine.Fuel.LowerHeatingValue;
            double battery = motor >= 0 ? motor / _motorEfficiency : motor * _motorEfficiency;
            double cost = fuel + equivalence * battery;
            if (cost >= best) return;
            best = cost;
            split = new(engine < 1 ? HybridMode.ElectricOnly : Math.Abs(motor) < 1 ? HybridMode.EngineOnly : motor > 0 ? HybridMode.Blended : HybridMode.Charging, engine, motor);
        }
    }
}
