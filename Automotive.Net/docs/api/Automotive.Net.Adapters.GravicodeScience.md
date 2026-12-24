# Automotive.Net.Adapters.GravicodeScience

[All packages](README.md)

## CoastDownResult

`record` in `Automotive.Net.Adapters.GravicodeScience`

| Member | Description |
|---|---|
| `new CoastDownResult(double DragCoefficient, double RollingResistance, double FitErrorKph)` |  |
| `double DragCoefficient` |  |
| `double RollingResistance` |  |
| `double FitErrorKph` | Root mean square difference between the fitted and the measured speed. |

## SignalScience

`static class` in `Automotive.Net.Adapters.GravicodeScience`

Signal processing and parameter identification with Gravicode.Science.

| Member | Description |
|---|---|
| `TimeSeries LowPass(TimeSeries signal, double cutoffHz, double sampleRateHz, int order = 4)` | Zero-phase Butterworth low-pass filter. The signal is resampled to a constant rate first. |
| `ValueTuple<double[], double[]> Spectrum(TimeSeries signal, double sampleRateHz, int segment = 1024)` | Power spectral density by Welch's method, for vibration and ride analysis. |
| `CoastDownResult IdentifyRoadLoad(TimeSeries speed, double massKg, double frontalAreaM2, double airDensity = 1.184)` | Identifies drag and rolling resistance from a coast-down test on a level road by fitting the closed-form speed curve. |
