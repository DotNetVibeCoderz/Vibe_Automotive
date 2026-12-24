using Automotive.Net.Units;
using Automotive.Net.Vehicles;

namespace Automotive.Net.EV;

/// <summary>Static electrical properties of a pack.</summary>
public static class BatterySpecExtensions
{
    public static double CapacityAh(this BatterySpec b) => b.CellCapacity.AmpereHours * b.ParallelCells;
    public static double ResistanceOhm(this BatterySpec b) => b.CellResistanceOhm * b.SeriesCells / b.ParallelCells;

    /// <summary>Pack open-circuit voltage at a state of charge.</summary>
    public static double OpenCircuitVoltageAt(this BatterySpec b, double soc) => b.SeriesCells * CellOcv(b, soc);

    public static double CellOcv(this BatterySpec b, double soc)
    {
        var table = b.OpenCircuitVoltage;
        double x = Math.Clamp(soc, 0, 1) * (table.Count - 1);
        int i = Math.Min((int)x, table.Count - 2);
        return table[i] + (table[i + 1] - table[i]) * (x - i);
    }

    public static Energy NominalEnergy(this BatterySpec b)
    {
        double sum = 0;
        for (int i = 0; i < 100; i++) sum += b.OpenCircuitVoltageAt((i + 0.5) / 100);
        return Energy.FromWattHours(sum / 100 * b.CapacityAh());
    }
}

/// <summary>Electrical and thermal state of a pack.</summary>
public readonly record struct BatteryState(double Soc, double Voltage, double Current, double TemperatureC, double HeatWatts);

/// <summary>
/// First-order equivalent-circuit pack model (OCV, series resistance, one RC pair) with a lumped thermal mass.
/// Positive current discharges the pack.
/// </summary>
public sealed class BatteryPack
{
    private const double RcResistanceShare = 0.4, RcTimeConstant = 30;
    private readonly double _capacityCoulombs, _heatCapacity;
    private double _rcVoltage;

    public BatteryPack(BatterySpec spec, double soc = 0.9, double temperatureC = 25, double stateOfHealth = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stateOfHealth);
        Spec = spec;
        StateOfHealth = stateOfHealth;
        _capacityCoulombs = spec.CapacityAh() * 3600 * stateOfHealth;
        _heatCapacity = spec.PackMass.Kilograms * 900;
        State = new(soc, spec.OpenCircuitVoltageAt(soc), 0, temperatureC, 0);
    }

    public BatterySpec Spec { get; }
    public double StateOfHealth { get; }
    public BatteryState State { get; private set; }

    /// <summary>Heat rejected to coolant or air per kelvin above ambient, W/K.</summary>
    public double CoolingWattsPerKelvin { get; init; } = 60;

    /// <summary>Resistance rises in the cold and as the pack ages.</summary>
    public double Resistance => Spec.ResistanceOhm() * Math.Exp(0.02 * Math.Max(0, 25 - State.TemperatureC)) * (1 + 1.5 * (1 - StateOfHealth));

    /// <summary>Applies a terminal power demand for one step. Power beyond the pack limits is clipped.</summary>
    /// <returns>The terminal power that was delivered, in watts.</returns>
    public double Step(double watts, double dt, double ambientC = 25)
    {
        watts = Math.Clamp(watts, State.Soc >= 1 ? 0 : -Spec.MaxCharge.Watts, State.Soc <= 0 ? 0 : Spec.MaxDischarge.Watts);
        double e = Spec.OpenCircuitVoltageAt(State.Soc) - _rcVoltage, r = Resistance * (1 - RcResistanceShare);
        // P = (E - I R) I. The smaller root is the physical one.
        double discriminant = Math.Max(0, e * e - 4 * r * watts);
        return StepCurrent((e - Math.Sqrt(discriminant)) / (2 * r), dt, ambientC);
    }

    /// <summary>Applies a current for one step and returns the terminal power.</summary>
    public double StepCurrent(double current, double dt, double ambientC = 25)
    {
        double resistance = Resistance, r0 = resistance * (1 - RcResistanceShare), r1 = resistance * RcResistanceShare;
        double decay = Math.Exp(-dt / RcTimeConstant);
        _rcVoltage = _rcVoltage * decay + r1 * current * (1 - decay);
        double soc = Math.Clamp(State.Soc - current * dt / _capacityCoulombs, 0, 1);
        double voltage = Spec.OpenCircuitVoltageAt(soc) - _rcVoltage - r0 * current;
        double heat = current * current * r0 + _rcVoltage * _rcVoltage / r1;
        double temperature = State.TemperatureC + (heat - CoolingWattsPerKelvin * (State.TemperatureC - ambientC)) * dt / _heatCapacity;
        State = new(soc, voltage, current, temperature, heat);
        return voltage * current;
    }
}

/// <summary>Extended Kalman filter for state of charge. Works with a drifting current sensor and an unknown start value.</summary>
public sealed class SocEstimator
{
    private readonly BatterySpec _spec;
    private readonly double _capacity, _r0, _r1;
    private const double Tau = 30, ProcessSoc = 1e-10, ProcessRc = 1e-4;
    private double _soc, _rc, _p00 = 0.05, _p01, _p11 = 1;

    public SocEstimator(BatterySpec spec, double initialSoc, double stateOfHealth = 1)
    {
        _spec = spec;
        _soc = initialSoc;
        _capacity = spec.CapacityAh() * 3600 * stateOfHealth;
        _r0 = spec.ResistanceOhm() * 0.6;
        _r1 = spec.ResistanceOhm() * 0.4;
    }

    public double Soc => _soc;

    /// <summary>One-sigma uncertainty of the estimate.</summary>
    public double StandardDeviation => Math.Sqrt(_p00);

    /// <summary>Standard deviation of the pack voltage measurement, volts.</summary>
    public double VoltageNoise { get; init; } = 0.5;

    public double Update(double current, double voltage, double dt)
    {
        double a = Math.Exp(-dt / Tau);
        _soc = Math.Clamp(_soc - current * dt / _capacity, 0, 1);
        _rc = _rc * a + _r1 * current * (1 - a);
        _p00 += ProcessSoc * dt;
        _p01 *= a;
        _p11 = _p11 * a * a + ProcessRc * dt;

        // Measurement: V = OCV(soc) - Vrc - R0 I, so H = [dOCV/dsoc, -1].
        const double h = 0.01;
        double slope = (_spec.OpenCircuitVoltageAt(_soc + h) - _spec.OpenCircuitVoltageAt(_soc - h)) / (Math.Min(1, _soc + h) - Math.Max(0, _soc - h));
        double innovation = voltage - (_spec.OpenCircuitVoltageAt(_soc) - _rc - _r0 * current);
        double s = slope * slope * _p00 - 2 * slope * _p01 + _p11 + VoltageNoise * VoltageNoise;
        double k0 = (_p00 * slope - _p01) / s, k1 = (_p01 * slope - _p11) / s;
        _soc = Math.Clamp(_soc + k0 * innovation, 0, 1);
        _rc += k1 * innovation;
        double p00 = _p00 - k0 * (slope * _p00 - _p01), p01 = _p01 - k0 * (slope * _p01 - _p11), p11 = _p11 - k1 * (slope * _p01 - _p11);
        (_p00, _p01, _p11) = (Math.Max(p00, 1e-9), p01, Math.Max(p11, 1e-9));
        return _soc;
    }
}

/// <summary>State of health from measured data.</summary>
public static class SohEstimator
{
    /// <summary>Capacity health from the charge moved between two rested states of charge.</summary>
    public static double FromPartialCharge(BatterySpec spec, double ampereHours, double socFrom, double socTo)
    {
        double window = Math.Abs(socTo - socFrom);
        if (window < 0.1) throw new ArgumentException("At least a 10 % state-of-charge window is needed for a usable estimate.");
        return Math.Abs(ampereHours) / window / spec.CapacityAh();
    }

    /// <summary>Resistance ratio to a new pack. End of life is commonly taken as 2.</summary>
    public static double ResistanceGrowth(BatterySpec spec, double measuredOhm) => measuredOhm / spec.ResistanceOhm();
}

/// <summary>Semi-empirical ageing: square-root calendar loss plus throughput-based cycle loss, both temperature activated.</summary>
public sealed record DegradationModel(double CalendarFactor, double CycleFactor, double ActivationKelvin = 3500)
{
    public static DegradationModel For(string chemistry) => chemistry.Equals("LFP", StringComparison.OrdinalIgnoreCase)
        ? new(0.012, 0.0000125) : new(0.019, 0.000040);

    /// <summary>Remaining capacity fraction after some years of use.</summary>
    /// <param name="meanSoc">Average storage state of charge, 0–1.</param>
    /// <param name="fastChargeShare">Share of energy charged with DC fast charging, 0–1.</param>
    public double StateOfHealth(double years, double equivalentFullCycles, double temperatureC, double meanSoc = 0.6, double fastChargeShare = 0)
    {
        double thermal = Math.Exp(ActivationKelvin * (1 / 298.15 - 1 / (temperatureC + 273.15)));
        double calendar = CalendarFactor * Math.Sqrt(Math.Max(0, years)) * thermal * (0.6 + 0.8 * meanSoc);
        double cycle = CycleFactor * equivalentFullCycles * (1 + 0.5 * (thermal - 1)) * (1 + 0.6 * fastChargeShare);
        return Math.Max(0, 1 - calendar - cycle);
    }
}

/// <summary>Traction motor with inverter: torque envelope and combined efficiency.</summary>
public sealed class ElectricDrive(MotorSpec spec)
{
    private readonly double _base = spec.PeakPower.Watts / spec.PeakTorque.NewtonMeters, _max = spec.MaxSpeed.RadiansPerSecond;

    public MotorSpec Spec { get; } = spec;

    /// <summary>Speed where the constant-torque region ends, rad/s.</summary>
    public double BaseSpeed => _base;

    /// <summary>Largest motoring or generating torque at a speed (rad/s).</summary>
    public double MaxTorque(double omega) => omega > _max ? 0 : omega <= _base ? Spec.PeakTorque.NewtonMeters : Spec.PeakPower.Watts / omega;

    /// <summary>Loss model: copper ~ T², iron ~ ω, windage ~ ω³ plus a constant. Scaled so the best point meets the rated peak efficiency.</summary>
    public double Losses(double omega, double torque)
    {
        double t = torque / Spec.PeakTorque.NewtonMeters, w = omega / _base, p = Spec.PeakPower.Watts;
        double scale = (1 - Spec.PeakEfficiency) / 0.0755;
        double weakening = w > 1 ? 1 + 0.15 * (w - 1) : 1;
        return scale * p * (0.0035 + 0.085 * t * t * weakening + 0.012 * w + 0.0012 * w * w * w);
    }

    /// <summary>Efficiency from battery to shaft when motoring, or shaft to battery when braking.</summary>
    public double Efficiency(double omega, double torque)
    {
        double shaft = Math.Abs(omega * torque);
        if (shaft < 1) return 0;
        double loss = Losses(omega, torque);
        return torque * omega > 0 ? shaft / (shaft + loss) : Math.Max(0, 1 - loss / shaft);
    }

    /// <summary>DC power for a shaft operating point; negative when power flows back to the battery.</summary>
    public double DcPower(double omega, double torque) => omega * torque + (omega == 0 && torque == 0 ? 0 : Losses(omega, torque));
}

public sealed record ChargePoint(double Minutes, double Soc, double PowerKw, double Voltage, double TemperatureC);

public sealed record ChargingSession(IReadOnlyList<ChargePoint> Points, double EnergyToBatteryKwh, double EnergyFromGridKwh, double Minutes)
{
    public double AverageKw => Minutes > 0 ? EnergyToBatteryKwh / (Minutes / 60) : 0;
}

/// <summary>Charging with a constant-power start, a state-of-charge taper and temperature derating.</summary>
public static class ChargingSimulator
{
    public static ChargingSession Run(BatterySpec spec, Power charger, double fromSoc, double toSoc, double temperatureC = 25, double stateOfHealth = 1, double chargerEfficiency = 0.93)
    {
        if (fromSoc is < 0 or > 1 || toSoc <= fromSoc || toSoc > 1) throw new ArgumentOutOfRangeException(nameof(toSoc), "Charging needs 0 ≤ from < to ≤ 1.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(charger.Watts);
        const double dt = 5;
        var pack = new BatteryPack(spec, fromSoc, temperatureC, stateOfHealth) { CoolingWattsPerKelvin = 250 };
        var points = new List<ChargePoint> { new(0, fromSoc, 0, pack.State.Voltage, temperatureC) };
        double t = 0, joules = 0;
        while (pack.State.Soc < toSoc && t < 48 * 3600)
        {
            double delivered = -pack.Step(-Math.Min(charger.Watts, AcceptedPower(spec, pack.State.Soc, pack.State.TemperatureC)), dt, temperatureC);
            joules += delivered * dt;
            t += dt;
            if (t % 60 == 0 || pack.State.Soc >= toSoc) points.Add(new(t / 60, pack.State.Soc, delivered / 1000, pack.State.Voltage, pack.State.TemperatureC));
        }
        return new(points, joules / 3.6e6, joules / 3.6e6 / chargerEfficiency, t / 60);
    }

    /// <summary>Charge power the pack accepts, in watts.</summary>
    public static double AcceptedPower(BatterySpec spec, double soc, double temperatureC)
    {
        double taper = soc < 0.1 ? 0.6 + 4 * soc : soc < 0.5 ? 1 : soc < 0.8 ? 1 - 1.5 * (soc - 0.5) : Math.Max(0.04, 0.55 - 2.6 * (soc - 0.8));
        double cold = Math.Clamp((temperatureC + 5) / 25, 0.05, 1), hot = Math.Clamp((55 - temperatureC) / 10, 0, 1);
        return spec.MaxCharge.Watts * taper * Math.Min(cold, hot);
    }
}

public sealed record BalancingReport(double SpreadPercent, int WeakestCell, double UsableCapacityFraction, double PassiveBalanceHours, double EnergyDissipatedWh);

/// <summary>Effect of cell imbalance on a series string.</summary>
public static class BalancingAnalysis
{
    /// <param name="cellSoc">State of charge of each series cell, 0–1.</param>
    /// <param name="bleedCurrent">Passive balancing current in amperes.</param>
    public static BalancingReport Analyze(BatterySpec spec, IReadOnlyList<double> cellSoc, double bleedCurrent = 0.2)
    {
        if (cellSoc.Count == 0) throw new ArgumentException("At least one cell is required.", nameof(cellSoc));
        double min = cellSoc.Min(), max = cellSoc.Max(), ah = spec.CapacityAh();
        double dissipated = cellSoc.Sum(s => (s - min) * ah * spec.CellOcv(s));
        // The fullest cell ends charging and the emptiest ends discharging, so the spread is lost.
        return new((max - min) * 100, cellSoc.ToList().IndexOf(min), 1 - (max - min), (max - min) * ah / bleedCurrent, dissipated);
    }
}
