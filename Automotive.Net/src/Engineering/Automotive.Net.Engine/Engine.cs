using Automotive.Net.Units;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Engine;

/// <summary>Fuel data at typical pump quality.</summary>
/// <param name="LowerHeatingValue">J/kg.</param>
/// <param name="CarbonKgPerKg">Kilograms of CO₂ per kilogram of fuel burned.</param>
public sealed record FuelProperties(FuelKind Kind, double LowerHeatingValue, double DensityKgPerLiter, double StoichiometricAfr, double CarbonKgPerKg)
{
    public static FuelProperties Gasoline { get; } = new(FuelKind.Gasoline, 42.9e6, 0.745, 14.6, 3.09);
    public static FuelProperties Diesel { get; } = new(FuelKind.Diesel, 42.7e6, 0.835, 14.5, 3.16);
    public static FuelProperties Of(FuelKind kind) => kind == FuelKind.Diesel ? Diesel : Gasoline;
}

/// <summary>Geometric quantities of a reciprocating engine.</summary>
public static class EngineGeometry
{
    public static Volume Displacement(this EngineSpec e) => new(e.Cylinders * Math.PI / 4 * Math.Pow(e.Bore.Meters, 2) * e.Stroke.Meters);
    public static Volume ClearanceVolume(this EngineSpec e) => new(e.Displacement().CubicMeters / e.Cylinders / (e.CompressionRatio - 1));
    public static Speed MeanPistonSpeed(this EngineSpec e, AngularSpeed speed) => new(2 * e.Stroke.Meters * speed.RevolutionsPerMinute / 60);

    /// <summary>Brake mean effective pressure of a four-stroke engine.</summary>
    public static Pressure Bmep(this EngineSpec e, Torque torque) => new(4 * Math.PI * torque.NewtonMeters / e.Displacement().CubicMeters);
}

/// <summary>Full-load torque and part-load fuel consumption of an engine.</summary>
public sealed class EnginePerformance
{
    // Willans line: fuel power = (brake + friction work) / indicated efficiency.
    private readonly double _indicatedEfficiency;
    private readonly double _displacement;
    private readonly double[] _rpm, _torque;

    public EnginePerformance(EngineSpec spec)
    {
        Spec = spec;
        Fuel = FuelProperties.Of(spec.Fuel);
        _displacement = spec.Displacement().CubicMeters;
        _indicatedEfficiency = spec.Fuel == FuelKind.Diesel ? 0.46 : 0.30 + 0.0085 * spec.CompressionRatio;
        var curve = spec.FullLoadTorque.OrderBy(p => p.Rpm).ToArray();
        _rpm = [.. curve.Select(p => p.Rpm)];
        _torque = [.. curve.Select(p => p.TorqueNm)];
        for (double n = spec.IdleRpm; n <= spec.MaxRpm; n += 10)
        {
            double t = MaxTorque(n), p = t * n * Math.PI / 30;
            if (t > PeakTorque.TorqueNm) PeakTorque = new(n, t);
            if (p > PeakPower.Watts) (PeakPower, PeakPowerRpm) = (new(p), n);
        }
    }

    public EngineSpec Spec { get; }
    public FuelProperties Fuel { get; }
    public TorquePoint PeakTorque { get; }
    public Power PeakPower { get; }
    public double PeakPowerRpm { get; }

    /// <summary>Full-load torque in N·m. Zero above the rev limit.</summary>
    public double MaxTorque(double rpm)
    {
        if (rpm > Spec.MaxRpm) return 0;
        int i = Array.BinarySearch(_rpm, rpm);
        if (i >= 0) return _torque[i];
        i = ~i;
        if (i == 0) return _torque[0] * Math.Max(0, rpm / _rpm[0]);
        if (i == _rpm.Length) return _torque[^1];
        return _torque[i - 1] + (_torque[i] - _torque[i - 1]) * (rpm - _rpm[i - 1]) / (_rpm[i] - _rpm[i - 1]);
    }

    /// <summary>Drag torque of the closed-throttle engine (friction plus pumping), positive number.</summary>
    public double FrictionTorque(double rpm)
    {
        double fmep = (Spec.Fuel == FuelKind.Diesel ? 1.15e5 : 1.0e5) + 12.0 * rpm + 0.0012 * rpm * rpm;
        return fmep * _displacement / (4 * Math.PI);
    }

    /// <summary>Fuel mass flow in kg/s for a brake torque. Overrun cuts fuel to zero.</summary>
    public double FuelFlow(double rpm, double torque)
    {
        if (rpm <= 0) return 0;
        double omega = rpm * Math.PI / 30, friction = FrictionTorque(rpm);
        if (torque <= -friction) return 0;
        double enrichment = 1;
        double max = MaxTorque(rpm);
        if (Spec.Fuel == FuelKind.Gasoline && max > 0 && torque / max > 0.85) enrichment += 0.6 * (torque / max - 0.85);
        return (torque + friction) * omega / (_indicatedEfficiency * Fuel.LowerHeatingValue) * enrichment;
    }

    public double IdleFuelFlow => FuelFlow(Spec.IdleRpm, 0);

    /// <summary>Brake specific fuel consumption in g/kWh.</summary>
    public double Bsfc(double rpm, double torque)
    {
        double watts = torque * rpm * Math.PI / 30;
        return watts <= 0 ? double.PositiveInfinity : FuelFlow(rpm, torque) * 3.6e9 / watts;
    }

    public double BrakeEfficiency(double rpm, double torque) => torque <= 0 ? 0 : 3.6e9 / (Bsfc(rpm, torque) * Fuel.LowerHeatingValue);

    /// <summary>The torque and speed that make a given power with the least fuel.</summary>
    public (double Rpm, double Torque) BestOperatingPoint(double watts)
    {
        (double Rpm, double Torque) best = (PeakPowerRpm, MaxTorque(PeakPowerRpm));
        double flow = double.PositiveInfinity;
        for (double n = Math.Max(Spec.IdleRpm, 1000); n <= Spec.MaxRpm; n += 50)
        {
            double t = watts / (n * Math.PI / 30);
            if (t > MaxTorque(n)) continue;
            double f = FuelFlow(n, t);
            if (f < flow) (flow, best) = (f, (n, t));
        }
        return best;
    }
}

/// <summary>State at a corner of an ideal cycle.</summary>
public readonly record struct CyclePoint(string Name, double VolumeM3, double PressurePa, double TemperatureK);

public sealed record IdealCycle(string Name, IReadOnlyList<CyclePoint> Points, double Efficiency, double MeanEffectivePressurePa);

/// <summary>Air-standard cycles for one cylinder.</summary>
public static class IdealCycles
{
    private const double Gamma = 1.4, R = 287.05, Cv = R / (Gamma - 1), Cp = Gamma * Cv;

    public static IdealCycle Otto(EngineSpec e, double heatPerKg = 1.8e6, double p1 = 101_325, double t1 = 300)
    {
        double r = e.CompressionRatio, v2 = e.ClearanceVolume().CubicMeters, v1 = v2 * r;
        double t2 = t1 * Math.Pow(r, Gamma - 1), p2 = p1 * Math.Pow(r, Gamma);
        double t3 = t2 + heatPerKg / Cv, p3 = p2 * t3 / t2;
        double t4 = t3 / Math.Pow(r, Gamma - 1), p4 = p3 / Math.Pow(r, Gamma);
        double efficiency = 1 - Math.Pow(r, 1 - Gamma), mass = p1 * v1 / (R * t1);
        return new("Otto", [new("1 BDC", v1, p1, t1), new("2 end of compression", v2, p2, t2), new("3 end of combustion", v2, p3, t3), new("4 end of expansion", v1, p4, t4)],
            efficiency, efficiency * heatPerKg * mass / (v1 - v2));
    }

    public static IdealCycle Diesel(EngineSpec e, double cutoff = 2.2, double p1 = 101_325, double t1 = 300)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(cutoff, 1);
        double r = e.CompressionRatio, v2 = e.ClearanceVolume().CubicMeters, v1 = v2 * r, v3 = v2 * cutoff;
        double t2 = t1 * Math.Pow(r, Gamma - 1), p2 = p1 * Math.Pow(r, Gamma), t3 = t2 * cutoff;
        double p4 = p2 * Math.Pow(v3 / v1, Gamma), t4 = t1 * p4 / p1;
        double efficiency = 1 - Math.Pow(r, 1 - Gamma) * (Math.Pow(cutoff, Gamma) - 1) / (Gamma * (cutoff - 1)), mass = p1 * v1 / (R * t1);
        return new("Diesel", [new("1 BDC", v1, p1, t1), new("2 end of compression", v2, p2, t2), new("3 cutoff", v3, p2, t3), new("4 end of expansion", v1, p4, t4)],
            efficiency, efficiency * Cp * (t3 - t2) * mass / (v1 - v2));
    }
}

/// <summary>Settings for the single-zone combustion model. Angles are degrees after firing TDC.</summary>
public sealed record CombustionSettings
{
    public double Rpm { get; init; } = 3000;
    public double ManifoldPressureKpa { get; init; } = 95;
    public double IntakeTemperatureK { get; init; } = 320;
    public double StartOfCombustionDeg { get; init; } = -18;
    public double DurationDeg { get; init; } = 50;
    public double Lambda { get; init; } = 1.0;
    public double CombustionEfficiency { get; init; } = 0.96;
    public double ConnectingRodRatio { get; init; } = 3.3;
}

/// <summary>Cylinder traces over the closed part of the cycle and derived indicators.</summary>
public sealed record CombustionResult(double[] CrankAngle, double[] VolumeLiters, double[] PressureBar, double[] TemperatureK, double[] BurnedFraction,
    double PeakPressureBar, double PeakPressureAngle, double ImepBar, double IndicatedEfficiency, double Ca50);

/// <summary>Single-zone model with Wiebe heat release and Woschni-type wall heat loss, from intake to exhaust bottom dead centre.</summary>
public static class CombustionSimulator
{
    public static CombustionResult Run(EngineSpec engine, CombustionSettings settings)
    {
        const double step = 0.25, r = 287.0;
        double vd = engine.Displacement().CubicMeters / engine.Cylinders, vc = engine.ClearanceVolume().CubicMeters;
        double bore = engine.Bore.Meters, area = Math.PI / 4 * bore * bore, secondsPerDegree = 1 / (6 * settings.Rpm);
        double pistonSpeed = 2 * engine.Stroke.Meters * settings.Rpm / 60, wall = 450;
        var fuel = FuelProperties.Of(engine.Fuel);

        double Volume(double deg)
        {
            double a = deg * Math.PI / 180, k = settings.ConnectingRodRatio;
            return vc + vd / 2 * (1 + k - Math.Cos(a) - Math.Sqrt(k * k - Math.Sin(a) * Math.Sin(a)));
        }
        double Burned(double deg) => deg <= settings.StartOfCombustionDeg ? 0
            : 1 - Math.Exp(-5 * Math.Pow((deg - settings.StartOfCombustionDeg) / settings.DurationDeg, 3));

        int n = (int)(360 / step) + 1;
        double[] angle = new double[n], volume = new double[n], pressure = new double[n], temperature = new double[n], burned = new double[n];
        double p = settings.ManifoldPressureKpa * 1000, t = settings.IntakeTemperatureK, v = Volume(-180);
        double mass = p * v / (r * t), fuelMass = mass / (1 + fuel.StoichiometricAfr * settings.Lambda);
        double heat = fuelMass * fuel.LowerHeatingValue * settings.CombustionEfficiency, work = 0, ca50 = double.NaN, peak = 0, peakAngle = 0;
        for (int i = 0; i < n; i++)
        {
            double deg = -180 + i * step;
            if (i > 0)
            {
                double next = Volume(deg), dv = next - v, x = Burned(deg);
                // Specific heats rise with temperature, which matters after combustion starts.
                double gamma = Math.Clamp(1.40 - 7.0e-5 * (t - 300), 1.24, 1.40);
                double h = 3.26 * Math.Pow(bore, -0.2) * Math.Pow(p / 1000, 0.8) * Math.Pow(t, -0.55) * Math.Pow(2.28 * pistonSpeed + (x > 0 ? 3 : 0), 0.8);
                double loss = h * (2 * area + 4 * v / bore) * (t - wall) * step * secondsPerDegree;
                double dq = heat * (x - burned[i - 1]) - loss;
                double old = p;
                p = (p * (v - (gamma - 1) / 2 * dv) + (gamma - 1) * dq) / (next + (gamma - 1) / 2 * dv);
                work += (old + p) / 2 * dv;
                v = next;
                t = p * v / (mass * r);
                burned[i] = x;
                if (double.IsNaN(ca50) && x >= 0.5) ca50 = deg;
            }
            if (p > peak) (peak, peakAngle) = (p, deg);
            (angle[i], volume[i], pressure[i], temperature[i]) = (deg, v * 1000, p / 1e5, t);
        }
        return new(angle, volume, pressure, temperature, burned, peak / 1e5, peakAngle, work / vd / 1e5, work / (fuelMass * fuel.LowerHeatingValue), ca50);
    }
}
