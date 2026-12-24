# Automotive.Net.Signals

[All packages](README.md)

## MeasurementSet

`class` in `Automotive.Net.Signals`

A named group of series from one test, drive or simulation.

| Member | Description |
|---|---|
| `IReadOnlyCollection<TimeSeries> Series` |  |
| `TimeSeries this[string name]` |  |
| `bool Contains(string name)` |  |
| `bool TryGet(string name, ref TimeSeries series)` |  |
| `TimeSeries Add(SignalDefinition definition, int capacity = 0)` |  |
| `TimeSeries Add(TimeSeries series)` |  |
| `void WriteCsv(TextWriter writer)` | Writes one row per timestamp of the first series; other signals are interpolated. |
| `MeasurementSet ReadCsv(TextReader reader)` | Reads the format written by `WriteCsv`: a time column, then `name[unit]` columns. |

## SeriesStatistics

`struct` in `Automotive.Net.Signals`

Summary of a series.

| Member | Description |
|---|---|
| `new SeriesStatistics(int Count, double Min, double Max, double Mean, double StandardDeviation, double Rms)` | Summary of a series. |
| `int Count` |  |
| `double Min` |  |
| `double Max` |  |
| `double Mean` |  |
| `double StandardDeviation` |  |
| `double Rms` |  |

## SignalDefinition

`record` in `Automotive.Net.Signals`

Describes a measured or simulated quantity.

| Member | Description |
|---|---|
| `new SignalDefinition(string Name, string Unit, double Min = -Infinity, double Max = Infinity, string Description = default)` | Describes a measured or simulated quantity. |
| `string Name` |  |
| `string Unit` |  |
| `double Min` |  |
| `double Max` |  |
| `string Description` |  |
| `bool InRange(double value)` |  |

## TimeSeries

`class` in `Automotive.Net.Signals`

Samples of one signal. Times are seconds and must not decrease. Values live in two flat arrays, which keeps long recordings compact and lets the statistics use SIMD.

| Member | Description |
|---|---|
| `new TimeSeries(SignalDefinition definition, int capacity = 0)` |  |
| `new TimeSeries(SignalDefinition definition, ReadOnlySpan<double> times, ReadOnlySpan<double> values)` |  |
| `SignalDefinition Definition` |  |
| `int Count` |  |
| `ReadOnlySpan<double> Times` |  |
| `ReadOnlySpan<double> Values` |  |
| `double Duration` |  |
| `double Last` |  |
| `void Append(double time, double value)` |  |
| `double At(double time)` | Linear interpolation, clamped to the first and last sample. |
| `SeriesStatistics Statistics()` |  |
| `TimeSeries Resample(double interval)` | Samples the series at a fixed interval. |
| `TimeSeries Slice(double from, double to)` |  |
| `double Integrate()` | Trapezoidal integral over time. |
| `TimeSeries Derivative(string name, string unit)` | Central-difference derivative. |
| `TimeSeries Smooth(int window)` | Centred moving average over `window` samples. |
