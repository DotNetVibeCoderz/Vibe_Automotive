# Automotive.Net.Engine

[All packages](README.md)

## CombustionResult

`record` in `Automotive.Net.Engine`

Cylinder traces over the closed part of the cycle and derived indicators.

| Member | Description |
|---|---|
| `new CombustionResult(double[] CrankAngle, double[] VolumeLiters, double[] PressureBar, double[] TemperatureK, double[] BurnedFraction, double PeakPressureBar, double PeakPressureAngle, double ImepBar, double IndicatedEfficiency, double Ca50)` | Cylinder traces over the closed part of the cycle and derived indicators. |
| `double[] CrankAngle` |  |
| `double[] VolumeLiters` |  |
| `double[] PressureBar` |  |
| `double[] TemperatureK` |  |
| `double[] BurnedFraction` |  |
| `double PeakPressureBar` |  |
| `double PeakPressureAngle` |  |
| `double ImepBar` |  |
| `double IndicatedEfficiency` |  |
| `double Ca50` |  |

## CombustionSettings

`record` in `Automotive.Net.Engine`

Settings for the single-zone combustion model. Angles are degrees after firing TDC.

| Member | Description |
|---|---|
| `double Rpm` |  |
| `double ManifoldPressureKpa` |  |
| `double IntakeTemperatureK` |  |
| `double StartOfCombustionDeg` |  |
| `double DurationDeg` |  |
| `double Lambda` |  |
| `double CombustionEfficiency` |  |
| `double ConnectingRodRatio` |  |

## CombustionSimulator

`static class` in `Automotive.Net.Engine`

Single-zone model with Wiebe heat release and Woschni-type wall heat loss, from intake to exhaust bottom dead centre.

| Member | Description |
|---|---|
| `CombustionResult Run(EngineSpec engine, CombustionSettings settings)` |  |

## CyclePoint

`struct` in `Automotive.Net.Engine`

State at a corner of an ideal cycle.

| Member | Description |
|---|---|
| `new CyclePoint(string Name, double VolumeM3, double PressurePa, double TemperatureK)` | State at a corner of an ideal cycle. |
| `string Name` |  |
| `double VolumeM3` |  |
| `double PressurePa` |  |
| `double TemperatureK` |  |

## EngineGeometry

`static class` in `Automotive.Net.Engine`

Geometric quantities of a reciprocating engine.

| Member | Description |
|---|---|
| `Volume Displacement(EngineSpec e)` |  |
| `Volume ClearanceVolume(EngineSpec e)` |  |
| `Speed MeanPistonSpeed(EngineSpec e, AngularSpeed speed)` |  |
| `Pressure Bmep(EngineSpec e, Torque torque)` | Brake mean effective pressure of a four-stroke engine. |

## EnginePerformance

`class` in `Automotive.Net.Engine`

Full-load torque and part-load fuel consumption of an engine.

| Member | Description |
|---|---|
| `new EnginePerformance(EngineSpec spec)` |  |
| `EngineSpec Spec` |  |
| `FuelProperties Fuel` |  |
| `TorquePoint PeakTorque` |  |
| `Power PeakPower` |  |
| `double PeakPowerRpm` |  |
| `double IdleFuelFlow` |  |
| `double MaxTorque(double rpm)` | Full-load torque in N·m. Zero above the rev limit. |
| `double FrictionTorque(double rpm)` | Drag torque of the closed-throttle engine (friction plus pumping), positive number. |
| `double FuelFlow(double rpm, double torque)` | Fuel mass flow in kg/s for a brake torque. Overrun cuts fuel to zero. |
| `double Bsfc(double rpm, double torque)` | Brake specific fuel consumption in g/kWh. |
| `double BrakeEfficiency(double rpm, double torque)` |  |
| `ValueTuple<double, double> BestOperatingPoint(double watts)` | The torque and speed that make a given power with the least fuel. |

## FuelProperties

`record` in `Automotive.Net.Engine`

Fuel data at typical pump quality.

| Member | Description |
|---|---|
| `new FuelProperties(FuelKind Kind, double LowerHeatingValue, double DensityKgPerLiter, double StoichiometricAfr, double CarbonKgPerKg)` | Fuel data at typical pump quality. |
| `FuelKind Kind` |  |
| `double LowerHeatingValue` | J/kg. |
| `double DensityKgPerLiter` |  |
| `double StoichiometricAfr` |  |
| `double CarbonKgPerKg` | Kilograms of CO₂ per kilogram of fuel burned. |
| `FuelProperties Gasoline` |  |
| `FuelProperties Diesel` |  |
| `FuelProperties Of(FuelKind kind)` |  |

## IdealCycle

`record` in `Automotive.Net.Engine`

| Member | Description |
|---|---|
| `new IdealCycle(string Name, IReadOnlyList<CyclePoint> Points, double Efficiency, double MeanEffectivePressurePa)` |  |
| `string Name` |  |
| `IReadOnlyList<CyclePoint> Points` |  |
| `double Efficiency` |  |
| `double MeanEffectivePressurePa` |  |

## IdealCycles

`static class` in `Automotive.Net.Engine`

Air-standard cycles for one cylinder.

| Member | Description |
|---|---|
| `IdealCycle Otto(EngineSpec e, double heatPerKg = 1800000, double p1 = 101325, double t1 = 300)` |  |
| `IdealCycle Diesel(EngineSpec e, double cutoff = 2.2, double p1 = 101325, double t1 = 300)` |  |
