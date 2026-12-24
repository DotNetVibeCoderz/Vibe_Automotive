# Automotive.Net.Simulation

[All packages](README.md)

## AccelerateThenBrakeDriver

`class` in `Automotive.Net.Simulation`

Full throttle until a target speed, then an optional full stop.

| Member | Description |
|---|---|
| `new AccelerateThenBrakeDriver(double targetSpeed, bool brake = true)` | Full throttle until a target speed, then an optional full stop. |
| `DriverInputs Drive(ref VehicleMotion m, double dt)` |  |

## DriveCycle

`record` in `Automotive.Net.Simulation`

A target speed over time.

| Member | Description |
|---|---|
| `new DriveCycle(string Name, double[] Time, double[] SpeedKph)` | A target speed over time. |
| `string Name` |  |
| `double[] Time` |  |
| `double[] SpeedKph` |  |
| `double Duration` |  |
| `double DistanceKm` | Distance in kilometres. |
| `double SpeedAt(double time)` |  |

## DriveCycles

`static class` in `Automotive.Net.Simulation`

Regulatory and synthetic speed profiles.

| Member | Description |
|---|---|
| `DriveCycle Urban` | European urban cycle, 195 s. |
| `DriveCycle ExtraUrban` | Extra-urban cycle, 400 s, up to 120 km/h. |
| `DriveCycle Nedc` | New European Driving Cycle: four urban cycles and one extra-urban cycle, 1180 s and about 11 km. |
| `IReadOnlyList<DriveCycle> All` |  |
| `DriveCycle Congested(double duration = 900, int seed = 7)` | Stop-and-go traffic with random stops, similar to a congested Indonesian city centre. |

## DriverInputs

`struct` in `Automotive.Net.Simulation`

Pedals and steering. Throttle and brake are 0–1; steering is the road-wheel angle in radians, left positive.

| Member | Description |
|---|---|
| `new DriverInputs(double Throttle, double Brake, double Steering)` | Pedals and steering. Throttle and brake are 0–1; steering is the road-wheel angle in radians, left positive. |
| `double Throttle` |  |
| `double Brake` |  |
| `double Steering` |  |

## FlatRoad

`record` in `Automotive.Net.Simulation`

| Member | Description |
|---|---|
| `new FlatRoad(double Friction = 1, double Grade = 0)` |  |
| `double Friction` |  |
| `double Grade` |  |
| `double GradeAt(double distance)` |  |
| `double FrictionAt(double distance)` |  |

## IDriver

`interface` in `Automotive.Net.Simulation`

Turns the current motion into pedal and steering inputs. Create a new driver for every run.

| Member | Description |
|---|---|
| `DriverInputs Drive(ref VehicleMotion motion, double dt)` |  |

## IRoad

`interface` in `Automotive.Net.Simulation`

Road grade and grip along the driven distance.

| Member | Description |
|---|---|
| `double GradeAt(double distance)` |  |
| `double FrictionAt(double distance)` |  |

## IVehicleDynamicsEngine

`interface` in `Automotive.Net.Simulation`

A physics engine. The managed engine is built in; Chrono.Net is available as an adapter.

| Member | Description |
|---|---|
| `string Name` |  |
| `bool IsAvailable` |  |
| `SimulationResult Run(VehicleScenario scenario, CancellationToken cancellationToken = default)` | Runs a scenario. Implementations only record signals; metrics are added by the runner. |

## ManagedVehicleEngine

`class` in `Automotive.Net.Simulation`

Built-in engine: longitudinal dynamics with powertrain, battery and fuel, combined with a dynamic single-track (bicycle) model with saturating tyres. Runs on every platform, thousands of times faster than real time.

| Member | Description |
|---|---|
| `string Name` |  |
| `bool IsAvailable` |  |
| `SimulationResult Run(VehicleScenario s, CancellationToken cancellationToken = default)` |  |

## Metric

`record` in `Automotive.Net.Simulation`

One engineering result with its unit.

| Member | Description |
|---|---|
| `new Metric(string Name, double Value, string Unit)` | One engineering result with its unit. |
| `string Name` |  |
| `double Value` |  |
| `string Unit` |  |

## OpenLoopDriver

`class` in `Automotive.Net.Simulation`

Replays fixed inputs as a function of time.

| Member | Description |
|---|---|
| `new OpenLoopDriver(Func<double, DriverInputs> inputs)` | Replays fixed inputs as a function of time. |
| `DriverInputs Drive(ref VehicleMotion m, double dt)` |  |

## PathFollowingDriver

`class` in `Automotive.Net.Simulation`

Follows a lateral path with look-ahead steering while holding speed.

| Member | Description |
|---|---|
| `new PathFollowingDriver(Func<double, double> lateralPath, double speed, double wheelbase)` | Follows a lateral path with look-ahead steering while holding speed. |
| `DriverInputs Drive(ref VehicleMotion m, double dt)` |  |

## SegmentedRoad

`record` in `Automotive.Net.Simulation`

Road made of consecutive segments; the last one continues forever.

| Member | Description |
|---|---|
| `new SegmentedRoad(IReadOnlyList<ValueTuple<double, double, double>> Segments)` | Road made of consecutive segments; the last one continues forever. |
| `IReadOnlyList<ValueTuple<double, double, double>> Segments` |  |
| `double GradeAt(double distance)` |  |
| `double FrictionAt(double distance)` |  |

## SimulationAnalyzer

`static class` in `Automotive.Net.Simulation`

Turns recorded signals into engineering metrics.

| Member | Description |
|---|---|
| `string TopSpeed` |  |
| `string DistanceKm` |  |
| `string ZeroToHundred` |  |
| `string BrakingDistance` |  |
| `string FuelConsumption` |  |
| `string Co2` |  |
| `string EnergyConsumption` |  |
| `string FinalSoc` |  |
| `string PeakLateral` |  |
| `string MaxPathError` |  |
| `IReadOnlyList<Metric> Analyze(VehicleScenario scenario, MeasurementSet signals)` |  |

## SimulationBatch

`static class` in `Automotive.Net.Simulation`

Batch runs and comparison.

| Member | Description |
|---|---|
| `IReadOnlyList<SweepPoint> Sweep(IReadOnlyList<double> values, Func<double, VehicleScenario> scenario, IVehicleDynamicsEngine engine = default, CancellationToken cancellationToken = default)` | Runs one scenario per parameter value in parallel and returns the results in input order. |
| `IReadOnlyList<ValueTuple<string, string, double, double, double>> Compare(SimulationResult first, SimulationResult second)` | Difference of each shared metric, second minus first, in absolute and relative terms. |

## SimulationResult

`record` in `Automotive.Net.Simulation`

Recorded signals and metrics of a run.

| Member | Description |
|---|---|
| `string RunId` |  |
| `string ScenarioName` |  |
| `string VehicleId` |  |
| `string Engine` |  |
| `SimulationStatus Status` |  |
| `MeasurementSet Signals` |  |
| `IReadOnlyList<Metric> Metrics` |  |
| `string Error` |  |
| `double? this[string metric]` |  |

## SimulationRunner

`class` in `Automotive.Net.Simulation`

Runs scenarios on an engine, computes metrics and announces the result.

| Member | Description |
|---|---|
| `new SimulationRunner(IVehicleDynamicsEngine engine = default, IEventBus events = default)` | Runs scenarios on an engine, computes metrics and announces the result. |
| `Task<SimulationResult> RunAsync(VehicleScenario scenario, CancellationToken cancellationToken = default)` |  |
| `SimulationResult Run(VehicleScenario scenario, CancellationToken cancellationToken = default)` |  |

## SimulationSignals

`static class` in `Automotive.Net.Simulation`

Names of the signals every engine records.

| Member | Description |
|---|---|
| `string Speed` |  |
| `string Acceleration` |  |
| `string LateralAcceleration` |  |
| `string YawRate` |  |
| `string X` |  |
| `string Y` |  |
| `string Heading` |  |
| `string Distance` |  |
| `string Steering` |  |
| `string Throttle` |  |
| `string Brake` |  |
| `string EngineRpm` |  |
| `string EngineTorque` |  |
| `string Gear` |  |
| `string FuelUsed` |  |
| `string MotorTorque` |  |
| `string Soc` |  |
| `string BatteryPower` |  |
| `string BatteryTemperature` |  |
| `string TractivePower` |  |

## SimulationStatus

`enum` in `Automotive.Net.Simulation`

Values: `Completed`, `StoppedByCondition`, `Failed`

## SpeedFollowingDriver

`class` in `Automotive.Net.Simulation`

Speed controller with a one-second preview, used to follow a cycle or hold a speed.

| Member | Description |
|---|---|
| `new SpeedFollowingDriver(Func<double, double> targetSpeed, double massKg, double maxForceN, double maxBrakeForceN)` | Speed controller with a one-second preview, used to follow a cycle or hold a speed. |
| `DriverInputs Drive(ref VehicleMotion m, double dt)` |  |

## SweepPoint

`record` in `Automotive.Net.Simulation`

One point of a parameter sweep.

| Member | Description |
|---|---|
| `new SweepPoint(double Value, SimulationResult Result)` | One point of a parameter sweep. |
| `double Value` |  |
| `SimulationResult Result` |  |

## ValidationReport

`record` in `Automotive.Net.Simulation`

Checks a simulation against measured data.

| Member | Description |
|---|---|
| `new ValidationReport(string Signal, double Rmse, double MaxError, double Correlation)` | Checks a simulation against measured data. |
| `string Signal` |  |
| `double Rmse` |  |
| `double MaxError` |  |
| `double Correlation` |  |
| `ValidationReport Compare(TimeSeries simulated, TimeSeries measured)` |  |

## VehicleMotion

`struct` in `Automotive.Net.Simulation`

What the driver can see. SI units; heading is counter-clockwise from +X.

| Member | Description |
|---|---|
| `new VehicleMotion(double Time, double X, double Y, double Heading, double Speed, double Distance)` | What the driver can see. SI units; heading is counter-clockwise from +X. |
| `double Time` |  |
| `double X` |  |
| `double Y` |  |
| `double Heading` |  |
| `double Speed` |  |
| `double Distance` |  |

## VehicleScenario

`record` in `Automotive.Net.Simulation`

Everything needed to repeat a simulation.

| Member | Description |
|---|---|
| `string Name` |  |
| `VehicleDefinition Vehicle` |  |
| `TimeSpan Duration` |  |
| `Func<IDriver> Driver` | Creates a fresh driver, because drivers keep controller state. |
| `double InitialSpeedKph` |  |
| `double PayloadKg` |  |
| `IRoad Road` |  |
| `double HeadwindMs` |  |
| `double AmbientC` |  |
| `double InitialSoc` |  |
| `double StepSeconds` |  |
| `double RecordSeconds` | Interval between recorded samples. |
| `Func<VehicleMotion, bool> StopWhen` | Stops early, for example when the vehicle has come to rest. |
| `double TotalMassKg` |  |
| `VehicleScenario FollowCycle(VehicleDefinition vehicle, DriveCycle cycle, double payloadKg = 75)` | Follows a drive cycle. |
| `VehicleScenario Cruise(VehicleDefinition vehicle, double speedKph, double seconds = 120)` | Holds a constant speed. |
| `VehicleScenario AccelerationAndBraking(VehicleDefinition vehicle, double targetKph = 100)` | Full-throttle start to a target speed followed by an emergency stop. |
| `VehicleScenario DoubleLaneChange(VehicleDefinition vehicle, double speedKph = 80, double friction = 1)` | ISO 3888-1 style double lane change. |
| `double LaneChangePath(double x)` | Lateral target of the lane change: 3.5 m left between 45 m and 100 m, then back. |
