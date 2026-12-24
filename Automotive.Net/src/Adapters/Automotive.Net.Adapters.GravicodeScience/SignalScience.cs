using Automotive.Net.Signals;
using Automotive.Net.Simulation;
using Automotive.Net.Units;
using Automotive.Net.Vehicles;
using Gravicode.Science.SciNet;

namespace Automotive.Net.Adapters.GravicodeScience;

/// <summary>Signal processing and parameter identification with Gravicode.Science.</summary>
public static class SignalScience
{
    /// <summary>Zero-phase Butterworth low-pass filter. The signal is resampled to a constant rate first.</summary>
    public static TimeSeries LowPass(TimeSeries signal, double cutoffHz, double sampleRateHz, int order = 4)
    {
        if (cutoffHz <= 0 || cutoffHz >= sampleRateHz / 2) throw new ArgumentOutOfRangeException(nameof(cutoffHz), "The cut-off must lie between zero and half the sample rate.");
        var even = signal.Resample(1 / sampleRateHz);
        var (b, a) = Signal.Butter(order, cutoffHz, fs: sampleRateHz);
        return new(signal.Definition, even.Times, Signal.Filtfilt(b, a, even.Values.ToArray()));
    }

    /// <summary>Power spectral density by Welch's method, for vibration and ride analysis.</summary>
    public static (double[] Hertz, double[] Density) Spectrum(TimeSeries signal, double sampleRateHz, int segment = 1024)
    {
        var even = signal.Resample(1 / sampleRateHz).Values.ToArray();
        var (f, p) = Signal.Welch(even, sampleRateHz, nperseg: Math.Min(segment, even.Length));
        return (f, p);
    }

    /// <summary>
    /// Identifies drag and rolling resistance from a coast-down test on a level road by fitting the closed-form speed curve.
    /// </summary>
    /// <param name="speed">Measured speed in km/h while coasting in neutral.</param>
    /// <param name="massKg">Vehicle mass including the equivalent mass of rotating parts.</param>
    public static CoastDownResult IdentifyRoadLoad(TimeSeries speed, double massKg, double frontalAreaM2, double airDensity = 1.184)
    {
        double[] t = [.. speed.Times.ToArray().Select(x => x - speed.Times[0])], v = [.. speed.Values.ToArray().Select(x => x / 3.6)];
        // m dv/dt = -(F0 + k v^2) has the solution v = sqrt(F0/k) * tan(c - t sqrt(F0 k) / m).
        static double model(double time, double[] p, double m)
        {
            double f0 = Math.Abs(p[0]) * 100, k = Math.Abs(p[1]) + 1e-6, root = Math.Sqrt(f0 / k);
            return root * Math.Tan(Math.Atan(p[2] * 10 / root) - time * Math.Sqrt(f0 * k) / m);
        }
        var fit = Optimize.CurveFit((time, p) => model(time, p, massKg), t, v, [1.5, 0.4, v[0] / 10]);
        double[] q = fit.Popt;
        double sum = 0;
        for (int i = 0; i < t.Length; i++) { double e = model(t[i], q, massKg) - v[i]; sum += e * e; }
        return new(2 * Math.Abs(q[1]) / airDensity / frontalAreaM2, Math.Abs(q[0]) * 100 / massKg / 9.80665, Math.Sqrt(sum / t.Length) * 3.6);
    }
}

/// <param name="FitErrorKph">Root mean square difference between the fitted and the measured speed.</param>
public sealed record CoastDownResult(double DragCoefficient, double RollingResistance, double FitErrorKph);
