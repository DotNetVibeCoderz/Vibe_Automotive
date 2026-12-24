# Automotive.Net.Mechanics

[All packages](README.md)

## BeamCalculator

`static class` in `Automotive.Net.Mechanics`

Euler–Bernoulli beam formulas for a point load at the tip (cantilever) or at mid-span.

| Member | Description |
|---|---|
| `BeamResult PointLoad(BeamSupport support, BeamSection section, EngineeringMaterial material, Length span, Force load)` |  |

## BeamResult

`record` in `Automotive.Net.Mechanics`

| Member | Description |
|---|---|
| `new BeamResult(double MaxMomentNm, double StressMpa, double DeflectionMm, double SafetyFactor, double MassKg, double FirstFrequencyHz)` |  |
| `double MaxMomentNm` |  |
| `double StressMpa` | Largest bending stress. |
| `double DeflectionMm` | Largest deflection. |
| `double SafetyFactor` |  |
| `double MassKg` |  |
| `double FirstFrequencyHz` |  |

## BeamSection

`struct` in `Automotive.Net.Mechanics`

Section properties for bending about the horizontal axis. SI units.

| Member | Description |
|---|---|
| `new BeamSection(double Area, double SecondMoment, double SectionModulus, double PolarMoment)` | Section properties for bending about the horizontal axis. SI units. |
| `double Area` |  |
| `double SecondMoment` |  |
| `double SectionModulus` |  |
| `double PolarMoment` |  |
| `BeamSection Rectangle(double width, double height)` |  |
| `BeamSection RectangularTube(double width, double height, double wall)` |  |
| `BeamSection Tube(double outerDiameter, double wall)` |  |

## BeamSupport

`enum` in `Automotive.Net.Mechanics`

Values: `Cantilever`, `SimplySupported`, `FixedFixed`

## BrakeDisc

`record` in `Automotive.Net.Mechanics`

A ventilated or solid brake disc treated as one thermal mass.

| Member | Description |
|---|---|
| `new BrakeDisc(double MassKg, double AreaM2, EngineeringMaterial Material)` | A ventilated or solid brake disc treated as one thermal mass. |
| `double MassKg` |  |
| `double AreaM2` |  |
| `EngineeringMaterial Material` |  |
| `BrakeDisc PassengerFront` |  |
| `double RisePerStop(Mass vehicle, Speed from, double discEnergyShare)` | Adiabatic temperature rise of one stop. |
| `ValueTuple<double[], double[]> RepeatedStops(Mass vehicle, Speed from, int stops, double decelerationMs2 = 5, double intervalSeconds = 30, double discEnergyShare = 0.35, double ambientC = 30)` | Disc temperature (°C) over repeated stops from one speed, with convection and radiation in between. |

## FatigueAnalysis

`static class` in `Automotive.Net.Mechanics`

Stress-life fatigue with rainflow counting, Goodman mean-stress correction and Miner's rule.

| Member | Description |
|---|---|
| `FatigueResult StressLife(ReadOnlySpan<double> stressMpa, EngineeringMaterial material, double concentration = 1)` |  |
| `double CyclesToFailure(double amplitudeMpa, EngineeringMaterial m)` | Basquin life for a fully reversed amplitude. |

## FatigueResult

`record` in `Automotive.Net.Mechanics`

| Member | Description |
|---|---|
| `new FatigueResult(double Damage, double RepeatsToFailure, int CycleCount, double MaxRangeMpa)` |  |
| `double Damage` |  |
| `double RepeatsToFailure` |  |
| `int CycleCount` |  |
| `double MaxRangeMpa` |  |

## QuarterCar

`record` in `Automotive.Net.Mechanics`

Quarter-car parameters (one corner). SI units.

| Member | Description |
|---|---|
| `new QuarterCar(double SprungMass, double UnsprungMass, double SpringRate, double Damping, double TireRate)` | Quarter-car parameters (one corner). SI units. |
| `double SprungMass` |  |
| `double UnsprungMass` |  |
| `double SpringRate` |  |
| `double Damping` |  |
| `double TireRate` |  |
| `QuarterCar Passenger` |  |
| `double DampingRatio` |  |
| `ValueTuple<double, double> NaturalFrequencies()` | Undamped body and wheel-hop frequencies in hertz. |
| `double Transmissibility(double hertz)` | Road-to-body displacement transmissibility at a frequency. |

## RideResult

`record` in `Automotive.Net.Mechanics`

Result of driving a quarter car over a rough road.

| Member | Description |
|---|---|
| `new RideResult(double[] Time, double[] Road, double[] BodyAcceleration, double[] SuspensionTravel, double ComfortRms, double TravelRmsMm, double TireLoadVariation)` | Result of driving a quarter car over a rough road. |
| `double[] Time` |  |
| `double[] Road` |  |
| `double[] BodyAcceleration` |  |
| `double[] SuspensionTravel` |  |
| `double ComfortRms` | Unweighted body acceleration, m/s² RMS. |
| `double TravelRmsMm` |  |
| `double TireLoadVariation` | RMS dynamic tyre load divided by static load. |

## RideSimulator

`static class` in `Automotive.Net.Mechanics`

Ride simulation on ISO 8608 road profiles.

| Member | Description |
|---|---|
| `double[] RoadProfile(RoadClass roadClass, double length, double spacing, int seed = 1)` | Synthesises a road from ISO 8608 roughness: Gd(n0) = 16·4^k ·10⁻⁶ m³ at n0 = 0.1 cycles/m. |
| `RideResult Run(QuarterCar car, RoadClass road, Speed speed, double duration = 10, int seed = 1)` |  |

## RoadClass

`enum` in `Automotive.Net.Mechanics`

Values: `A`, `B`, `C`, `D`, `E`

## StressState

`struct` in `Automotive.Net.Mechanics`

A plane or 3D stress state in pascals.

| Member | Description |
|---|---|
| `new StressState(double Sx, double Sy, double Sz, double Txy, double Tyz, double Tzx)` | A plane or 3D stress state in pascals. |
| `double Sx` |  |
| `double Sy` |  |
| `double Sz` |  |
| `double Txy` |  |
| `double Tyz` |  |
| `double Tzx` |  |
| `double VonMises` |  |
| `ValueTuple<double, double, double> Principal()` | Principal stresses in descending order. |
| `double SafetyFactor(EngineeringMaterial material)` |  |
