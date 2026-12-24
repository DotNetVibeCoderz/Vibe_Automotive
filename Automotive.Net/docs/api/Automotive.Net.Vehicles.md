# Automotive.Net.Vehicles

[All packages](README.md)

## AeroProperties

`record` in `Automotive.Net.Vehicles`

| Member | Description |
|---|---|
| `new AeroProperties(double DragCoefficient, Area FrontalArea, double LiftCoefficient = 0)` |  |
| `double DragCoefficient` |  |
| `Area FrontalArea` |  |
| `double LiftCoefficient` |  |

## BatterySpec

`record` in `Automotive.Net.Vehicles`

| Member | Description |
|---|---|
| `new BatterySpec(string Chemistry, int SeriesCells, int ParallelCells, ElectricCharge CellCapacity, IReadOnlyList<double> OpenCircuitVoltage, double CellResistanceOhm, Power MaxCharge, Power MaxDischarge, Mass PackMass)` |  |
| `string Chemistry` |  |
| `int SeriesCells` |  |
| `int ParallelCells` |  |
| `ElectricCharge CellCapacity` |  |
| `IReadOnlyList<double> OpenCircuitVoltage` | Cell OCV at evenly spaced states of charge from 0 to 1. |
| `double CellResistanceOhm` |  |
| `Power MaxCharge` |  |
| `Power MaxDischarge` |  |
| `Mass PackMass` |  |

## DrivenAxle

`enum` in `Automotive.Net.Vehicles`

Values: `Front`, `Rear`, `All`

## EngineSpec

`record` in `Automotive.Net.Vehicles`

| Member | Description |
|---|---|
| `new EngineSpec(string Code, FuelKind Fuel, int Cylinders, Length Bore, Length Stroke, double CompressionRatio, IReadOnlyList<TorquePoint> FullLoadTorque, double IdleRpm, double MaxRpm)` |  |
| `string Code` |  |
| `FuelKind Fuel` |  |
| `int Cylinders` |  |
| `Length Bore` |  |
| `Length Stroke` |  |
| `double CompressionRatio` |  |
| `IReadOnlyList<TorquePoint> FullLoadTorque` |  |
| `double IdleRpm` |  |
| `double MaxRpm` |  |

## FuelKind

`enum` in `Automotive.Net.Vehicles`

Values: `Gasoline`, `Diesel`

## MassProperties

`record` in `Automotive.Net.Vehicles`

| Member | Description |
|---|---|
| `new MassProperties(Mass Curb, Mass MaxGross, Length CenterOfGravityHeight, double FrontWeightFraction)` |  |
| `Mass Curb` |  |
| `Mass MaxGross` |  |
| `Length CenterOfGravityHeight` |  |
| `double FrontWeightFraction` | Share of the curb weight on the front axle, 0–1. |

## MotorSpec

`record` in `Automotive.Net.Vehicles`

| Member | Description |
|---|---|
| `new MotorSpec(string Type, Torque PeakTorque, Power PeakPower, AngularSpeed MaxSpeed, double PeakEfficiency)` |  |
| `string Type` |  |
| `Torque PeakTorque` |  |
| `Power PeakPower` |  |
| `AngularSpeed MaxSpeed` |  |
| `double PeakEfficiency` |  |

## PowertrainKind

`enum` in `Automotive.Net.Vehicles`

Values: `Combustion`, `Hybrid`, `BatteryElectric`

## TireSpec

`record` in `Automotive.Net.Vehicles`

| Member | Description |
|---|---|
| `new TireSpec(string Size, Length RollingRadius, double RollingResistance, double PeakFriction, double CorneringStiffness = 14)` |  |
| `string Size` |  |
| `Length RollingRadius` | Loaded radius used for speed and force conversion. |
| `double RollingResistance` |  |
| `double PeakFriction` |  |
| `double CorneringStiffness` | Axle cornering stiffness in N/rad per newton of vertical load. |

## TorquePoint

`struct` in `Automotive.Net.Vehicles`

A point of a full-load torque curve.

| Member | Description |
|---|---|
| `new TorquePoint(double Rpm, double TorqueNm)` | A point of a full-load torque curve. |
| `double Rpm` |  |
| `double TorqueNm` |  |

## TransmissionSpec

`record` in `Automotive.Net.Vehicles`

| Member | Description |
|---|---|
| `new TransmissionSpec(IReadOnlyList<double> GearRatios, double FinalDrive, double Efficiency, DrivenAxle Driven)` |  |
| `IReadOnlyList<double> GearRatios` |  |
| `double FinalDrive` |  |
| `double Efficiency` |  |
| `DrivenAxle Driven` |  |

## VehicleCatalog

`static class` in `Automotive.Net.Vehicles`

Generic reference vehicles for samples, tests and teaching. The numbers are typical for each class; they do not describe any real product.

| Member | Description |
|---|---|
| `VehicleDefinition Sedan` |  |
| `VehicleDefinition HybridSuv` |  |
| `VehicleDefinition ElectricHatch` |  |
| `VehicleDefinition Truck` |  |
| `VehicleDefinition ElectricBus` |  |
| `VehicleDefinition Motorcycle` |  |
| `VehicleDefinition ElectricScooter` |  |
| `IReadOnlyList<VehicleDefinition> All` |  |
| `VehicleDefinition Get(string id)` |  |

## VehicleCategory

`enum` in `Automotive.Net.Vehicles`

Values: `Hatchback`, `Sedan`, `Suv`, `Truck`, `Bus`, `Motorcycle`, `Scooter`, `OffRoad`

## VehicleDefinition

`record` in `Automotive.Net.Vehicles`

The design of a vehicle. One definition can be built thousands of times; each built vehicle is a `VehicleInstance`.

| Member | Description |
|---|---|
| `string Id` |  |
| `string Make` |  |
| `string Model` |  |
| `int ModelYear` |  |
| `VehicleCategory Category` |  |
| `PowertrainKind Powertrain` |  |
| `VehicleDimensions Dimensions` |  |
| `MassProperties Mass` |  |
| `AeroProperties Aero` |  |
| `TireSpec Tires` |  |
| `TransmissionSpec Transmission` |  |
| `EngineSpec Engine` |  |
| `MotorSpec Motor` |  |
| `BatterySpec Battery` |  |
| `Volume FuelTank` |  |
| `double AccessoryLoadWatts` |  |
| `bool IsTwoWheeler` |  |
| `string DisplayName` |  |

## VehicleDefinitionValidator

`class` in `Automotive.Net.Vehicles`

Engineering plausibility checks for a definition.

| Member | Description |
|---|---|
| `VehicleDefinitionValidator Instance` |  |

## VehicleDimensions

`record` in `Automotive.Net.Vehicles`

| Member | Description |
|---|---|
| `new VehicleDimensions(Length OverallLength, Length Width, Length Height, Length Wheelbase, Length Track, Length GroundClearance)` |  |
| `Length OverallLength` |  |
| `Length Width` |  |
| `Length Height` |  |
| `Length Wheelbase` |  |
| `Length Track` |  |
| `Length GroundClearance` |  |

## VehicleInstance

`record` in `Automotive.Net.Vehicles`

One physical vehicle with its own identity, configuration and condition.

| Member | Description |
|---|---|
| `string Id` |  |
| `string DefinitionId` |  |
| `Vin Vin` |  |
| `string VariantId` |  |
| `string PlateNumber` |  |
| `string OwnerId` |  |
| `DateOnly BuiltOn` |  |
| `double OdometerKm` |  |
| `VehicleInstance WithOdometer(double km)` | Returns the vehicle with a later odometer reading. Rollbacks are rejected. |

## VehiclePlatform

`record` in `Automotive.Net.Vehicles`

A group of definitions that share architecture and components.

| Member | Description |
|---|---|
| `new VehiclePlatform(string Id, string Name, IReadOnlyList<string> DefinitionIds)` | A group of definitions that share architecture and components. |
| `string Id` |  |
| `string Name` |  |
| `IReadOnlyList<string> DefinitionIds` |  |

## VehicleVariant

`record` in `Automotive.Net.Vehicles`

A trim level or market version derived from a definition.

| Member | Description |
|---|---|
| `new VehicleVariant(string Id, string DefinitionId, string Name, IReadOnlyDictionary<string, string> Options)` | A trim level or market version derived from a definition. |
| `string Id` |  |
| `string DefinitionId` |  |
| `string Name` |  |
| `IReadOnlyDictionary<string, string> Options` |  |
