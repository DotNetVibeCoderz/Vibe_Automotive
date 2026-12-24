# Automotive.Net.Powertrain

[All packages](README.md)

## GearAnalysis

`record` in `Automotive.Net.Powertrain`

What one gear can do.

| Member | Description |
|---|---|
| `new GearAnalysis(int Gear, double OverallRatio, double SpeedAtRedlineKph, double KphPer1000Rpm, double PeakTractiveForceN, double MaxGradePercent)` | What one gear can do. |
| `int Gear` |  |
| `double OverallRatio` |  |
| `double SpeedAtRedlineKph` |  |
| `double KphPer1000Rpm` |  |
| `double PeakTractiveForceN` |  |
| `double MaxGradePercent` |  |

## GearingAnalysis

`class` in `Automotive.Net.Powertrain`

Gear ratios, traction and top speed.

| Member | Description |
|---|---|
| `new GearingAnalysis(VehicleDefinition vehicle)` |  |
| `IReadOnlyList<GearAnalysis> Gears()` |  |
| `double RpmAt(int gear, double speed)` |  |
| `double SpeedAt(int gear, double rpm)` |  |
| `double TractiveForce(int gear, double speed)` | Full-load force at the wheels, in newtons. |
| `ValueTuple<Speed, int> TopSpeed()` | Highest steady speed on level road. |
| `double TractionLimit(VehicleDefinition v)` | Largest drive force the driven tyres can carry, ignoring load transfer. |

## HybridEnergyManager

`class` in `Automotive.Net.Powertrain`

Equivalent consumption minimisation (ECMS): each step picks the split with the lowest fuel plus fuel-equivalent battery power. The equivalence factor rises when the battery is low.

| Member | Description |
|---|---|
| `new HybridEnergyManager(VehicleDefinition vehicle, double targetSoc = 0.55)` |  |
| `PowerSplit Split(double demandWatts, double engineRpm, double soc)` |  |

## HybridMode

`enum` in `Automotive.Net.Powertrain`

Values: `ElectricOnly`, `EngineOnly`, `Blended`, `Charging`, `Regeneration`

## PowerSplit

`struct` in `Automotive.Net.Powertrain`

Power split decided by the energy manager, in watts at the gearbox input. Positive motor power drives.

| Member | Description |
|---|---|
| `new PowerSplit(HybridMode Mode, double EngineWatts, double MotorWatts)` | Power split decided by the energy manager, in watts at the gearbox input. Positive motor power drives. |
| `HybridMode Mode` |  |
| `double EngineWatts` |  |
| `double MotorWatts` |  |

## RoadLoad

`static class` in `Automotive.Net.Powertrain`

Resistance forces on a vehicle, in newtons.

| Member | Description |
|---|---|
| `double AirDensity` |  |
| `double Aerodynamic(VehicleDefinition v, double speed, double headwind = 0)` |  |
| `double Rolling(VehicleDefinition v, double massKg, double speed, double grade = 0)` | Rolling resistance with a mild speed dependence. |
| `double Grade(double massKg, double grade)` |  |
| `double Total(VehicleDefinition v, double massKg, double speed, double grade = 0, double headwind = 0)` |  |

## ShiftSchedule

`class` in `Automotive.Net.Powertrain`

Automatic gear choice with hysteresis.

| Member | Description |
|---|---|
| `new ShiftSchedule(VehicleDefinition vehicle)` | Automatic gear choice with hysteresis. |
| `int Gear` |  |
| `int Update(double speed, double demand)` | Updates the gear from vehicle speed (m/s) and driver demand (0–1). |
