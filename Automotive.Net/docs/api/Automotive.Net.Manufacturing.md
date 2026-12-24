# Automotive.Net.Manufacturing

[All packages](README.md)

## AssemblyTask

`record` in `Automotive.Net.Manufacturing`

A task of an assembly line with its predecessors.

| Member | Description |
|---|---|
| `new AssemblyTask(string Id, string Name, double Seconds, string[] Predecessors)` | A task of an assembly line with its predecessors. |
| `string Id` |  |
| `string Name` |  |
| `double Seconds` |  |
| `string[] Predecessors` |  |

## EquipmentReliability

`record` in `Automotive.Net.Manufacturing`

Reliability figures from a machine's failure log.

| Member | Description |
|---|---|
| `new EquipmentReliability(double MtbfHours, double MttrHours)` | Reliability figures from a machine's failure log. |
| `double MtbfHours` |  |
| `double MttrHours` |  |
| `double Availability` |  |
| `double PreventiveInterval(double maxFailureProbability = 0.1)` | Hours between preventive services so that the failure probability stays below a limit (constant failure rate). |
| `EquipmentReliability FromLog(double operatingHours, IReadOnlyCollection<double> repairHours)` |  |

## LineBalance

`record` in `Automotive.Net.Manufacturing`

| Member | Description |
|---|---|
| `new LineBalance(IReadOnlyList<LineStation> Stations, double TaktSeconds)` |  |
| `IReadOnlyList<LineStation> Stations` |  |
| `double TaktSeconds` |  |
| `double Efficiency` |  |
| `double BottleneckSeconds` |  |

## LineBalancer

`static class` in `Automotive.Net.Manufacturing`

Ranked positional weight line balancing.

| Member | Description |
|---|---|
| `double Takt(double availableMinutes, int demand)` |  |
| `LineBalance Balance(IReadOnlyList<AssemblyTask> tasks, double taktSeconds)` |  |

## LineStation

`record` in `Automotive.Net.Manufacturing`

| Member | Description |
|---|---|
| `new LineStation(int Number, IReadOnlyList<AssemblyTask> Tasks, double Seconds)` |  |
| `int Number` |  |
| `IReadOnlyList<AssemblyTask> Tasks` |  |
| `double Seconds` |  |

## Oee

`record` in `Automotive.Net.Manufacturing`

Overall Equipment Effectiveness (ISO 22400).

| Member | Description |
|---|---|
| `new Oee(double Availability, double Performance, double Quality)` | Overall Equipment Effectiveness (ISO 22400). |
| `double Availability` |  |
| `double Performance` |  |
| `double Quality` |  |
| `double Value` |  |
| `Oee Calculate(double plannedMinutes, double downtimeMinutes, double idealCycleSeconds, int total, int good)` |  |

## ProductionOrder

`record` in `Automotive.Net.Manufacturing`

| Member | Description |
|---|---|
| `string Id` |  |
| `string ProductId` |  |
| `int Quantity` |  |
| `double DueMinutes` | Due time in minutes from the start of the planning horizon. |
| `int Priority` |  |
| `ProductionOrderStatus Status` |  |
| `int Good` |  |
| `int Scrap` |  |

## ProductionOrderStatus

`enum` in `Automotive.Net.Manufacturing`

Values: `Planned`, `Released`, `InProgress`, `Completed`, `Cancelled`

## ProductionScheduler

`class` in `Automotive.Net.Manufacturing`

Flexible job-shop scheduling: a list scheduler improved by local search over order priorities.

| Member | Description |
|---|---|
| `new ProductionScheduler(IReadOnlyList<Workstation> workstations, IReadOnlyDictionary<string, Routing> routings)` | Flexible job-shop scheduling: a list scheduler improved by local search over order priorities. |
| `Schedule Plan(IReadOnlyList<ProductionOrder> orders, int iterations = 400, int seed = 1)` |  |

## Routing

`record` in `Automotive.Net.Manufacturing`

The ordered steps to make a product.

| Member | Description |
|---|---|
| `new Routing(string ProductId, IReadOnlyList<RoutingStep> Steps)` | The ordered steps to make a product. |
| `string ProductId` |  |
| `IReadOnlyList<RoutingStep> Steps` |  |

## RoutingStep

`record` in `Automotive.Net.Manufacturing`

One step of a routing.

| Member | Description |
|---|---|
| `new RoutingStep(int Sequence, string Name, string Capability, double MinutesPerUnit, double SetupMinutes = 0)` | One step of a routing. |
| `int Sequence` |  |
| `string Name` |  |
| `string Capability` | Kind of workstation that can perform the step. |
| `double MinutesPerUnit` |  |
| `double SetupMinutes` |  |

## Schedule

`record` in `Automotive.Net.Manufacturing`

| Member | Description |
|---|---|
| `new Schedule(IReadOnlyList<ScheduledOperation> Operations, double Makespan, double TotalTardiness)` |  |
| `IReadOnlyList<ScheduledOperation> Operations` |  |
| `double Makespan` |  |
| `double TotalTardiness` |  |
| `double Utilization(string workstationId)` |  |

## ScheduledOperation

`record` in `Automotive.Net.Manufacturing`

An operation placed on a workstation. Times are minutes from the start of the horizon.

| Member | Description |
|---|---|
| `new ScheduledOperation(string OrderId, string ProductId, RoutingStep Step, string WorkstationId, double Start, double End)` | An operation placed on a workstation. Times are minutes from the start of the horizon. |
| `string OrderId` |  |
| `string ProductId` |  |
| `RoutingStep Step` |  |
| `string WorkstationId` |  |
| `double Start` |  |
| `double End` |  |

## Workstation

`record` in `Automotive.Net.Manufacturing`

A machine, cell or manual station.

| Member | Description |
|---|---|
| `new Workstation(string Id, string Name, string Capability)` | A machine, cell or manual station. |
| `string Id` |  |
| `string Name` |  |
| `string Capability` |  |
