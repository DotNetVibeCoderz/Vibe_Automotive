# Automotive.Net.EV

[All packages](README.md)

## BalancingAnalysis

`static class` in `Automotive.Net.EV`

Effect of cell imbalance on a series string.

| Member | Description |
|---|---|
| `BalancingReport Analyze(BatterySpec spec, IReadOnlyList<double> cellSoc, double bleedCurrent = 0.2)` |  |

## BalancingReport

`record` in `Automotive.Net.EV`

| Member | Description |
|---|---|
| `new BalancingReport(double SpreadPercent, int WeakestCell, double UsableCapacityFraction, double PassiveBalanceHours, double EnergyDissipatedWh)` |  |
| `double SpreadPercent` |  |
| `int WeakestCell` |  |
| `double UsableCapacityFraction` |  |
| `double PassiveBalanceHours` |  |
| `double EnergyDissipatedWh` |  |

## BatteryPack

`class` in `Automotive.Net.EV`

First-order equivalent-circuit pack model (OCV, series resistance, one RC pair) with a lumped thermal mass. Positive current discharges the pack.

| Member | Description |
|---|---|
| `new BatteryPack(BatterySpec spec, double soc = 0.9, double temperatureC = 25, double stateOfHealth = 1)` |  |
| `BatterySpec Spec` |  |
| `double StateOfHealth` |  |
| `BatteryState State` |  |
| `double CoolingWattsPerKelvin` | Heat rejected to coolant or air per kelvin above ambient, W/K. |
| `double Resistance` | Resistance rises in the cold and as the pack ages. |
| `double Step(double watts, double dt, double ambientC = 25)` | Applies a terminal power demand for one step. Power beyond the pack limits is clipped. |
| `double StepCurrent(double current, double dt, double ambientC = 25)` | Applies a current for one step and returns the terminal power. |

## BatterySpecExtensions

`static class` in `Automotive.Net.EV`

Static electrical properties of a pack.

| Member | Description |
|---|---|
| `double CapacityAh(BatterySpec b)` |  |
| `double ResistanceOhm(BatterySpec b)` |  |
| `double OpenCircuitVoltageAt(BatterySpec b, double soc)` | Pack open-circuit voltage at a state of charge. |
| `double CellOcv(BatterySpec b, double soc)` |  |
| `Energy NominalEnergy(BatterySpec b)` |  |

## BatteryState

`struct` in `Automotive.Net.EV`

Electrical and thermal state of a pack.

| Member | Description |
|---|---|
| `new BatteryState(double Soc, double Voltage, double Current, double TemperatureC, double HeatWatts)` | Electrical and thermal state of a pack. |
| `double Soc` |  |
| `double Voltage` |  |
| `double Current` |  |
| `double TemperatureC` |  |
| `double HeatWatts` |  |

## ChargePoint

`record` in `Automotive.Net.EV`

| Member | Description |
|---|---|
| `new ChargePoint(double Minutes, double Soc, double PowerKw, double Voltage, double TemperatureC)` |  |
| `double Minutes` |  |
| `double Soc` |  |
| `double PowerKw` |  |
| `double Voltage` |  |
| `double TemperatureC` |  |

## ChargingSession

`record` in `Automotive.Net.EV`

| Member | Description |
|---|---|
| `new ChargingSession(IReadOnlyList<ChargePoint> Points, double EnergyToBatteryKwh, double EnergyFromGridKwh, double Minutes)` |  |
| `IReadOnlyList<ChargePoint> Points` |  |
| `double EnergyToBatteryKwh` |  |
| `double EnergyFromGridKwh` |  |
| `double Minutes` |  |
| `double AverageKw` |  |

## ChargingSimulator

`static class` in `Automotive.Net.EV`

Charging with a constant-power start, a state-of-charge taper and temperature derating.

| Member | Description |
|---|---|
| `ChargingSession Run(BatterySpec spec, Power charger, double fromSoc, double toSoc, double temperatureC = 25, double stateOfHealth = 1, double chargerEfficiency = 0.93)` |  |
| `double AcceptedPower(BatterySpec spec, double soc, double temperatureC)` | Charge power the pack accepts, in watts. |

## DegradationModel

`record` in `Automotive.Net.EV`

Semi-empirical ageing: square-root calendar loss plus throughput-based cycle loss, both temperature activated.

| Member | Description |
|---|---|
| `new DegradationModel(double CalendarFactor, double CycleFactor, double ActivationKelvin = 3500)` | Semi-empirical ageing: square-root calendar loss plus throughput-based cycle loss, both temperature activated. |
| `double CalendarFactor` |  |
| `double CycleFactor` |  |
| `double ActivationKelvin` |  |
| `DegradationModel For(string chemistry)` |  |
| `double StateOfHealth(double years, double equivalentFullCycles, double temperatureC, double meanSoc = 0.6, double fastChargeShare = 0)` | Remaining capacity fraction after some years of use. |

## ElectricDrive

`class` in `Automotive.Net.EV`

Traction motor with inverter: torque envelope and combined efficiency.

| Member | Description |
|---|---|
| `new ElectricDrive(MotorSpec spec)` | Traction motor with inverter: torque envelope and combined efficiency. |
| `MotorSpec Spec` |  |
| `double BaseSpeed` | Speed where the constant-torque region ends, rad/s. |
| `double MaxTorque(double omega)` | Largest motoring or generating torque at a speed (rad/s). |
| `double Losses(double omega, double torque)` | Loss model: copper ~ T², iron ~ ω, windage ~ ω³ plus a constant. Scaled so the best point meets the rated peak efficiency. |
| `double Efficiency(double omega, double torque)` | Efficiency from battery to shaft when motoring, or shaft to battery when braking. |
| `double DcPower(double omega, double torque)` | DC power for a shaft operating point; negative when power flows back to the battery. |

## SocEstimator

`class` in `Automotive.Net.EV`

Extended Kalman filter for state of charge. Works with a drifting current sensor and an unknown start value.

| Member | Description |
|---|---|
| `new SocEstimator(BatterySpec spec, double initialSoc, double stateOfHealth = 1)` |  |
| `double Soc` |  |
| `double StandardDeviation` | One-sigma uncertainty of the estimate. |
| `double VoltageNoise` | Standard deviation of the pack voltage measurement, volts. |
| `double Update(double current, double voltage, double dt)` |  |

## SohEstimator

`static class` in `Automotive.Net.EV`

State of health from measured data.

| Member | Description |
|---|---|
| `double FromPartialCharge(BatterySpec spec, double ampereHours, double socFrom, double socTo)` | Capacity health from the charge moved between two rested states of charge. |
| `double ResistanceGrowth(BatterySpec spec, double measuredOhm)` | Resistance ratio to a new pack. End of life is commonly taken as 2. |
