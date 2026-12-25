# Automotive.Net.Adapters.Cesium

[All packages](README.md)

## FleetGlobe

`static class` in `Automotive.Net.Adapters.Cesium`

Describes fleet data as globe entities. Add them with the controller of the Cesium.Net Blazor or Avalonia control.

| Member | Description |
|---|---|
| `EntityOptions Vehicle(Trip trip, string color = "#0B6871")` | A vehicle that moves along its track while the globe clock runs, followed by its path. |
| `EntityOptions Fence(GeoFence fence, string color = "#F2B705")` |  |
| `IReadOnlyList<EntityOptions> Routes(GeoPoint depot, RoutePlan plan)` | One line for each route, from the depot past its stops and back. |
