# Automotive.Net.Adapters.Chrono

[All packages](README.md)

## ChronoVehicleEngine

`class` in `Automotive.Net.Adapters.Chrono`

Multibody vehicle dynamics with Project Chrono. The scenario supplies driver, road grip and duration; the chassis is the closest Chrono template vehicle, not a model built from the `VehicleDefinition`.

| Member | Description |
|---|---|
| `string Name` |  |
| `bool IsAvailable` |  |
| `VehicleModel TemplateFor(VehicleDefinition vehicle)` | Chrono template used for a vehicle category. |
| `SimulationResult Run(VehicleScenario scenario, CancellationToken cancellationToken = default)` |  |
