using System.Numerics;
using Automotive.Net.Components;
using Automotive.Net.Native;
using Automotive.Net.Units;

namespace Automotive.Net.Mechanics;

/// <summary>A plane or 3D stress state in pascals.</summary>
public readonly record struct StressState(double Sx, double Sy, double Sz, double Txy, double Tyz, double Tzx)
{
    public double VonMises => Math.Sqrt(0.5 * ((Sx - Sy) * (Sx - Sy) + (Sy - Sz) * (Sy - Sz) + (Sz - Sx) * (Sz - Sx)) + 3 * (Txy * Txy + Tyz * Tyz + Tzx * Tzx));

    /// <summary>Principal stresses in descending order.</summary>
    public (double S1, double S2, double S3) Principal()
    {
        double mean = (Sx + Sy + Sz) / 3;
        double a = Sx - mean, b = Sy - mean, c = Sz - mean;
        double j2 = (a * a + b * b + c * c) / 2 + Txy * Txy + Tyz * Tyz + Tzx * Tzx;
        if (j2 < 1e-30) return (mean, mean, mean);
        double j3 = a * b * c + 2 * Txy * Tyz * Tzx - a * Tyz * Tyz - b * Tzx * Tzx - c * Txy * Txy;
        double r = 2 * Math.Sqrt(j2 / 3);
        double theta = Math.Acos(Math.Clamp(3 * Math.Sqrt(3) / 2 * j3 / Math.Pow(j2, 1.5), -1, 1)) / 3;
        return (mean + r * Math.Cos(theta), mean + r * Math.Cos(theta - 2 * Math.PI / 3), mean + r * Math.Cos(theta + 2 * Math.PI / 3));
    }

    public double SafetyFactor(EngineeringMaterial material) => material.YieldStrength.Pascals / VonMises;
}

/// <summary>Section properties for bending about the horizontal axis. SI units.</summary>
public readonly record struct BeamSection(double Area, double SecondMoment, double SectionModulus, double PolarMoment)
{
    public static BeamSection Rectangle(double width, double height) =>
        new(width * height, width * Math.Pow(height, 3) / 12, width * height * height / 6, width * height * (width * width + height * height) / 12);

    public static BeamSection RectangularTube(double width, double height, double wall)
    {
        double wi = width - 2 * wall, hi = height - 2 * wall;
        if (wall <= 0 || wi <= 0 || hi <= 0) throw new ArgumentOutOfRangeException(nameof(wall));
        double area = width * height - wi * hi, i = (width * Math.Pow(height, 3) - wi * Math.Pow(hi, 3)) / 12;
        double wm = width - wall, hm = height - wall; // Bredt's formula for a thin closed section
        return new(area, i, i / (height / 2), 2 * wall * wm * wm * hm * hm / (wm + hm));
    }

    public static BeamSection Tube(double outerDiameter, double wall)
    {
        double di = outerDiameter - 2 * wall;
        if (wall <= 0 || di < 0) throw new ArgumentOutOfRangeException(nameof(wall));
        double i = Math.PI / 64 * (Math.Pow(outerDiameter, 4) - Math.Pow(di, 4));
        return new(Math.PI / 4 * (outerDiameter * outerDiameter - di * di), i, i / (outerDiameter / 2), 2 * i);
    }
}

public enum BeamSupport { Cantilever, SimplySupported, FixedFixed }

/// <param name="DeflectionMm">Largest deflection.</param>
/// <param name="StressMpa">Largest bending stress.</param>
public sealed record BeamResult(double MaxMomentNm, double StressMpa, double DeflectionMm, double SafetyFactor, double MassKg, double FirstFrequencyHz);

/// <summary>Euler–Bernoulli beam formulas for a point load at the tip (cantilever) or at mid-span.</summary>
public static class BeamCalculator
{
    public static BeamResult PointLoad(BeamSupport support, BeamSection section, EngineeringMaterial material, Length span, Force load)
    {
        double l = span.Meters, f = load.Newtons, ei = material.YoungModulus.Pascals * section.SecondMoment;
        var (momentFactor, deflectionFactor, eigenvalue) = support switch
        {
            BeamSupport.Cantilever => (1.0, 1.0 / 3, 1.875104),
            BeamSupport.SimplySupported => (0.25, 1.0 / 48, Math.PI),
            _ => (0.125, 1.0 / 192, 4.730041),
        };
        double moment = momentFactor * f * l, stress = moment / section.SectionModulus;
        double massPerMetre = material.Density.KilogramsPerCubicMeter * section.Area;
        return new(moment, stress / 1e6, deflectionFactor * f * l * l * l / ei * 1000, material.YieldStrength.Pascals / stress,
            massPerMetre * l, eigenvalue * eigenvalue / (2 * Math.PI * l * l) * Math.Sqrt(ei / massPerMetre));
    }
}

public sealed record FatigueResult(double Damage, double RepeatsToFailure, int CycleCount, double MaxRangeMpa);

/// <summary>Stress-life fatigue with rainflow counting, Goodman mean-stress correction and Miner's rule.</summary>
public static class FatigueAnalysis
{
    /// <param name="stressMpa">Local elastic stress history.</param>
    /// <param name="concentration">Fatigue notch factor applied to the amplitude.</param>
    public static FatigueResult StressLife(ReadOnlySpan<double> stressMpa, EngineeringMaterial material, double concentration = 1)
    {
        var cycles = NativeKernels.Rainflow(stressMpa);
        int count = (int)Math.Round(cycles.Sum(c => c.Count));
        double uts = material.UltimateStrength.Megapascals, damage = 0, max = 0;
        foreach (var c in cycles)
        {
            double amplitude = c.Range / 2 * concentration;
            max = Math.Max(max, c.Range);
            if (amplitude <= 0) continue;
            double mean = Math.Max(0, c.Mean); // compressive mean stress is not credited
            if (mean + amplitude >= uts) return new(double.PositiveInfinity, 0, count, max);
            damage += c.Count / CyclesToFailure(amplitude / (1 - mean / uts), material);
        }
        return new(damage, damage > 0 ? 1 / damage : double.PositiveInfinity, count, max);
    }

    /// <summary>Basquin life for a fully reversed amplitude.</summary>
    public static double CyclesToFailure(double amplitudeMpa, EngineeringMaterial m) =>
        m.FatigueCycles * Math.Pow(amplitudeMpa / m.FatigueStrength.Megapascals, 1 / m.BasquinExponent);
}

/// <summary>Quarter-car parameters (one corner). SI units.</summary>
public sealed record QuarterCar(double SprungMass, double UnsprungMass, double SpringRate, double Damping, double TireRate)
{
    public static QuarterCar Passenger { get; } = new(320, 40, 22_000, 1_600, 200_000);

    /// <summary>Undamped body and wheel-hop frequencies in hertz.</summary>
    public (double Body, double WheelHop) NaturalFrequencies()
    {
        double a = SprungMass * UnsprungMass, b = -(SprungMass * (SpringRate + TireRate) + UnsprungMass * SpringRate), c = SpringRate * TireRate;
        double root = Math.Sqrt(b * b - 4 * a * c);
        return (Math.Sqrt((-b - root) / (2 * a)) / (2 * Math.PI), Math.Sqrt((-b + root) / (2 * a)) / (2 * Math.PI));
    }

    public double DampingRatio => Damping / (2 * Math.Sqrt(SpringRate * SprungMass));

    /// <summary>Road-to-body displacement transmissibility at a frequency.</summary>
    public double Transmissibility(double hertz)
    {
        double w = 2 * Math.PI * hertz;
        var s = new Complex(0, w);
        var link = SpringRate + Damping * s;
        var sprung = SprungMass * s * s + link;
        var unsprung = UnsprungMass * s * s + link + TireRate;
        return (link * TireRate / (sprung * unsprung - link * link)).Magnitude;
    }
}

public enum RoadClass { A, B, C, D, E }

/// <summary>Result of driving a quarter car over a rough road.</summary>
/// <param name="ComfortRms">Unweighted body acceleration, m/s² RMS.</param>
/// <param name="TireLoadVariation">RMS dynamic tyre load divided by static load.</param>
public sealed record RideResult(double[] Time, double[] Road, double[] BodyAcceleration, double[] SuspensionTravel, double ComfortRms, double TravelRmsMm, double TireLoadVariation);

/// <summary>Ride simulation on ISO 8608 road profiles.</summary>
public static class RideSimulator
{
    /// <summary>Synthesises a road from ISO 8608 roughness: Gd(n0) = 16·4^k ·10⁻⁶ m³ at n0 = 0.1 cycles/m.</summary>
    public static double[] RoadProfile(RoadClass roadClass, double length, double spacing, int seed = 1)
    {
        const int waves = 300;
        double nMin = 0.011, nMax = 2.83, dn = (nMax - nMin) / waves, g0 = 16e-6 * Math.Pow(4, (int)roadClass);
        var random = new Random(seed);
        int n = (int)(length / spacing) + 1;
        var z = new double[n];
        for (int k = 0; k < waves; k++)
        {
            double freq = nMin + (k + 0.5) * dn, amplitude = Math.Sqrt(2 * g0 * Math.Pow(freq / 0.1, -2) * dn), phase = random.NextDouble() * 2 * Math.PI;
            double step = 2 * Math.PI * freq * spacing;
            for (int i = 0; i < n; i++) z[i] += amplitude * Math.Sin(step * i + phase);
        }
        return z;
    }

    public static RideResult Run(QuarterCar car, RoadClass road, Speed speed, double duration = 10, int seed = 1)
    {
        const double dt = 0.001;
        int n = (int)(duration / dt);
        var z = RoadProfile(road, speed.MetersPerSecond * duration, speed.MetersPerSecond * dt, seed);
        double[] time = new double[n], acc = new double[n], travel = new double[n];
        // Start on the road surface to avoid an artificial step input.
        double xs = z[0], xu = z[0], vs = 0, vu = 0, sumA = 0, sumT = 0, sumF = 0;
        for (int i = 0; i < n; i++)
        {
            double suspension = car.SpringRate * (xu - xs) + car.Damping * (vu - vs), tire = car.TireRate * (z[i] - xu);
            double a = suspension / car.SprungMass;
            vs += a * dt; // semi-implicit Euler is stable here: wheel hop is near 12 Hz and dt is 1 ms
            vu += (tire - suspension) / car.UnsprungMass * dt;
            xs += vs * dt;
            xu += vu * dt;
            time[i] = i * dt; acc[i] = a; travel[i] = xs - xu;
            sumA += a * a; sumT += travel[i] * travel[i]; sumF += tire * tire;
        }
        double staticLoad = (car.SprungMass + car.UnsprungMass) * Physics.Gravity;
        return new(time, z[..n], acc, travel, Math.Sqrt(sumA / n), Math.Sqrt(sumT / n) * 1000, Math.Sqrt(sumF / n) / staticLoad);
    }
}

/// <summary>A ventilated or solid brake disc treated as one thermal mass.</summary>
public sealed record BrakeDisc(double MassKg, double AreaM2, EngineeringMaterial Material)
{
    public static BrakeDisc PassengerFront { get; } = new(7.2, 0.115, MaterialCatalog.CastIron);

    /// <summary>Adiabatic temperature rise of one stop.</summary>
    public double RisePerStop(Mass vehicle, Speed from, double discEnergyShare) => vehicle.KineticEnergy(from).Joules * discEnergyShare / (MassKg * Material.SpecificHeat);

    /// <summary>Disc temperature (°C) over repeated stops from one speed, with convection and radiation in between.</summary>
    public (double[] Time, double[] Celsius) RepeatedStops(Mass vehicle, Speed from, int stops, double decelerationMs2 = 5, double intervalSeconds = 30, double discEnergyShare = 0.35, double ambientC = 30)
    {
        double brakeTime = from.MetersPerSecond / decelerationMs2, dt = 0.1;
        if (intervalSeconds <= brakeTime) throw new ArgumentOutOfRangeException(nameof(intervalSeconds), "The interval must be longer than one stop.");
        int n = (int)(stops * intervalSeconds / dt);
        double[] t = new double[n], c = new double[n];
        double temperature = ambientC;
        for (int i = 0; i < n; i++)
        {
            double phase = i * dt % intervalSeconds;
            bool braking = phase < brakeTime;
            double v = braking ? from.MetersPerSecond - decelerationMs2 * phase : from.MetersPerSecond * Math.Min(1, (phase - brakeTime) / 10);
            double heat = braking ? vehicle.Kilograms * decelerationMs2 * v * discEnergyShare : 0;
            double h = 10 + 4.2 * v;
            double tk = temperature + 273.15, ta = ambientC + 273.15;
            double loss = AreaM2 * (h * (temperature - ambientC) + 0.55 * 5.670374e-8 * (Math.Pow(tk, 4) - Math.Pow(ta, 4)));
            temperature += (heat - loss) / (MassKg * Material.SpecificHeat) * dt;
            t[i] = i * dt;
            c[i] = temperature;
        }
        return (t, c);
    }
}
