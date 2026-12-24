# Automotive.Net.Manufacturing.Quality

[All packages](README.md)

## Capability

`record` in `Automotive.Net.Manufacturing.Quality`

Process capability against specification limits.

| Member | Description |
|---|---|
| `new Capability(double Cp, double Cpk, double Pp, double Ppk, double DefectsPerMillion)` | Process capability against specification limits. |
| `double Cp` | Potential capability (within-subgroup sigma). |
| `double Cpk` | Capability with centring. |
| `double Pp` |  |
| `double Ppk` | Long-term performance (overall sigma). |
| `double DefectsPerMillion` | Expected defects for a normal distribution. |

## Characteristic

`record` in `Automotive.Net.Manufacturing.Quality`

A measured feature with tolerance.

| Member | Description |
|---|---|
| `new Characteristic(string Id, string Name, double Nominal, double LowerTolerance, double UpperTolerance, string Unit, bool IsCritical = false)` | A measured feature with tolerance. |
| `string Id` |  |
| `string Name` |  |
| `double Nominal` |  |
| `double LowerTolerance` |  |
| `double UpperTolerance` |  |
| `string Unit` |  |
| `bool IsCritical` |  |
| `double Lower` |  |
| `double Upper` |  |

## ControlChart

`record` in `Automotive.Net.Manufacturing.Quality`

X̄–R control chart.

| Member | Description |
|---|---|
| `new ControlChart(double[] Means, double[] Ranges, double CenterLine, double Upper, double Lower, double MeanRange, double RangeUpper, double RangeLower, double Sigma, IReadOnlyList<SpcSignal> Signals)` | X̄–R control chart. |
| `double[] Means` |  |
| `double[] Ranges` |  |
| `double CenterLine` |  |
| `double Upper` |  |
| `double Lower` |  |
| `double MeanRange` |  |
| `double RangeUpper` |  |
| `double RangeLower` |  |
| `double Sigma` |  |
| `IReadOnlyList<SpcSignal> Signals` |  |
| `bool InControl` |  |

## Disposition

`enum` in `Automotive.Net.Manufacturing.Quality`

Values: `Accept`, `Rework`, `Reject`

## InspectionPlan

`record` in `Automotive.Net.Manufacturing.Quality`

Dimensional inspection plan for a product.

| Member | Description |
|---|---|
| `new InspectionPlan(string ProductId, IReadOnlyList<Characteristic> Characteristics)` | Dimensional inspection plan for a product. |
| `string ProductId` |  |
| `IReadOnlyList<Characteristic> Characteristics` |  |
| `ValueTuple<Disposition, IReadOnlyList<InspectionResult>> Evaluate(IReadOnlyDictionary<string, double> measurements)` |  |

## InspectionResult

`record` in `Automotive.Net.Manufacturing.Quality`

| Member | Description |
|---|---|
| `new InspectionResult(Characteristic Characteristic, double Measured)` |  |
| `Characteristic Characteristic` |  |
| `double Measured` |  |
| `bool Passed` |  |
| `double ToleranceUse` | Deviation as a share of the tolerance on that side; above 1 is out of tolerance. |

## Pareto

`static class` in `Automotive.Net.Manufacturing.Quality`

Pareto ranking of defect causes with cumulative share.

| Member | Description |
|---|---|
| `IReadOnlyList<ValueTuple<string, int, double>> Rank(IEnumerable<string> defects)` |  |

## Spc

`static class` in `Automotive.Net.Manufacturing.Quality`

Statistical process control (AIAG SPC constants).

| Member | Description |
|---|---|
| `ControlChart XbarR(IReadOnlyList<double[]> subgroups)` |  |
| `IReadOnlyList<SpcSignal> Rules(IReadOnlyList<double> points, double center, double sigma)` | Western Electric rules 1–4. |
| `Capability Capability(IReadOnlyList<double[]> subgroups, double lowerLimit, double upperLimit)` |  |

## SpcSignal

`record` in `Automotive.Net.Manufacturing.Quality`

A rule violation on a control chart.

| Member | Description |
|---|---|
| `new SpcSignal(int Subgroup, string Rule)` | A rule violation on a control chart. |
| `int Subgroup` |  |
| `string Rule` |  |
