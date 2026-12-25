# Automotive.Net.Fleet

[All packages](README.md)

## FleetAnalytics

`static class` in `Automotive.Net.Fleet`

| Member | Description |
|---|---|
| `IReadOnlyList<Utilization> Utilization(IEnumerable<Trip> trips, IEnumerable<string> vehicleIds, double availableHours)` | Driving time as a share of the available hours in a period. |

## MaintenanceForecast

`record` in `Automotive.Net.Fleet`

| Member | Description |
|---|---|
| `new MaintenanceForecast(string VehicleId, string Task, double DueAtKm, DateOnly DueDate, int DaysLeft, Money Cost)` |  |
| `string VehicleId` |  |
| `string Task` |  |
| `double DueAtKm` |  |
| `DateOnly DueDate` |  |
| `int DaysLeft` |  |
| `Money Cost` |  |
| `bool IsOverdue` |  |

## MaintenancePlanner

`static class` in `Automotive.Net.Fleet`

Predicts service dates from odometer and usage.

| Member | Description |
|---|---|
| `IReadOnlyList<MaintenanceTask> StandardTasks` |  |
| `IReadOnlyList<MaintenanceForecast> Plan(VehicleInstance vehicle, double kmPerDay, IReadOnlyList<MaintenanceTask> tasks, IReadOnlyList<MaintenanceState> states, DateOnly today)` |  |
| `Task<int> NotifyAsync(IEnumerable<MaintenanceForecast> plan, IEventBus events, int withinDays = 14, CancellationToken cancellationToken = default)` | Publishes an event for everything due within a number of days. |

## MaintenanceState

`record` in `Automotive.Net.Fleet`

When a task was last done on a vehicle.

| Member | Description |
|---|---|
| `new MaintenanceState(string VehicleId, string Task, double LastKm, DateOnly LastDate)` | When a task was last done on a vehicle. |
| `string VehicleId` |  |
| `string Task` |  |
| `double LastKm` |  |
| `DateOnly LastDate` |  |

## MaintenanceTask

`record` in `Automotive.Net.Fleet`

A periodic service. It is due at whichever limit comes first.

| Member | Description |
|---|---|
| `new MaintenanceTask(string Name, double EveryKm, int EveryMonths, Money EstimatedCost)` | A periodic service. It is due at whichever limit comes first. |
| `string Name` |  |
| `double EveryKm` |  |
| `int EveryMonths` |  |
| `Money EstimatedCost` |  |

## RoutePlan

`record` in `Automotive.Net.Fleet`

| Member | Description |
|---|---|
| `new RoutePlan(IReadOnlyList<VehicleRoute> Routes)` |  |
| `IReadOnlyList<VehicleRoute> Routes` |  |
| `double TotalKm` |  |

## RoutePlanner

`static class` in `Automotive.Net.Fleet`

Capacitated vehicle routing: Clarke–Wright savings followed by 2-opt on every route.

| Member | Description |
|---|---|
| `RoutePlan Plan(GeoPoint depot, IReadOnlyList<Stop> stops, double capacityKg, double detour = 1.3)` |  |
| `RoutePlan Plan(GeoPoint depot, IReadOnlyList<Stop> stops, double capacityKg, Func<GeoPoint, GeoPoint, double> distanceKm)` | Plans with any distance, for example from a road network. It may differ by direction, as with one-way streets. |

## Stop

`record` in `Automotive.Net.Fleet`

A delivery or visit.

| Member | Description |
|---|---|
| `new Stop(string Id, GeoPoint Position, double DemandKg)` | A delivery or visit. |
| `string Id` |  |
| `GeoPoint Position` |  |
| `double DemandKg` |  |

## Utilization

`record` in `Automotive.Net.Fleet`

| Member | Description |
|---|---|
| `new Utilization(string VehicleId, int Trips, double DistanceKm, double DrivingHours, double Share)` |  |
| `string VehicleId` |  |
| `int Trips` |  |
| `double DistanceKm` |  |
| `double DrivingHours` |  |
| `double Share` |  |

## VehicleCost

`record` in `Automotive.Net.Fleet`

| Member | Description |
|---|---|
| `new VehicleCost(string VehicleId, double DistanceKm, Money Energy, Money Maintenance, Money Fixed)` |  |
| `string VehicleId` |  |
| `double DistanceKm` |  |
| `Money Energy` |  |
| `Money Maintenance` |  |
| `Money Fixed` |  |
| `Money Total` |  |
| `Money PerKm` |  |

## VehicleRoute

`record` in `Automotive.Net.Fleet`

| Member | Description |
|---|---|
| `new VehicleRoute(IReadOnlyList<Stop> Stops, double DistanceKm, double LoadKg)` |  |
| `IReadOnlyList<Stop> Stops` |  |
| `double DistanceKm` |  |
| `double LoadKg` |  |
