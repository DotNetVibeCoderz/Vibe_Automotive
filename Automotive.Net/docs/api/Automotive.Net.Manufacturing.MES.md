# Automotive.Net.Manufacturing.MES

[All packages](README.md)

## ComponentTrace

`record` in `Automotive.Net.Manufacturing.MES`

A component lot or serial number built into a unit.

| Member | Description |
|---|---|
| `new ComponentTrace(string ComponentId, string SerialOrLot, int StepSequence, DateTimeOffset At)` | A component lot or serial number built into a unit. |
| `string ComponentId` |  |
| `string SerialOrLot` |  |
| `int StepSequence` |  |
| `DateTimeOffset At` |  |

## ManufacturingExecution

`class` in `Automotive.Net.Manufacturing.MES`

Shop-floor execution: releases orders, enforces the routing for every serialized unit, records component genealogy and closes orders. Not thread safe; use one instance per line controller.

| Member | Description |
|---|---|
| `new ManufacturingExecution(IEventBus events = default, TimeProvider clock = default)` | Shop-floor execution: releases orders, enforces the routing for every serialized unit, records component genealogy and closes orders. Not thread safe; use one instance per line controller. |
| `IReadOnlyCollection<ProductUnit> Units` |  |
| `IEnumerable<ProductionOrder> Orders` |  |
| `ProductionOrder Order(string id)` |  |
| `ProductUnit Unit(string serial)` |  |
| `void Release(ProductionOrder order, Routing routing)` |  |
| `ProductUnit StartUnit(string orderId, string serial)` | Starts the next unit of an order. Scrapped units may be replaced. |
| `RoutingStep NextStep(string serial)` | The step a unit has to do next, or null when it has finished. |
| `void Consume(string serial, string componentId, string serialOrLot)` |  |
| `ValueTask<UnitStatus> CompleteStepAsync(string serial, int sequence, string workstationId, string operatorId, bool passed = true, bool scrap = false, IReadOnlyDictionary<string, double> measurements = default, CancellationToken cancellationToken = default)` | Records the next step. A failed step must be repeated, unless the unit is scrapped. |
| `IReadOnlyDictionary<string, int> WorkInProcess()` | Units waiting at each routing step. |
| `IReadOnlyList<ProductUnit> WhereUsed(string serialOrLot)` | Backward trace for recalls: every unit that contains a component lot, including through sub-assemblies. |
| `double FirstPassYield()` | First-pass yield: share of finished units that never failed a step. |

## ProductUnit

`class` in `Automotive.Net.Manufacturing.MES`

A serialized product with its full production history.

| Member | Description |
|---|---|
| `string Serial` |  |
| `string OrderId` |  |
| `string ProductId` |  |
| `UnitStatus Status` |  |
| `IReadOnlyList<StepRecord> Steps` |  |
| `IReadOnlyList<ComponentTrace> Components` |  |

## StepRecord

`record` in `Automotive.Net.Manufacturing.MES`

What happened to one serialized unit at one routing step.

| Member | Description |
|---|---|
| `new StepRecord(int Sequence, string StepName, string WorkstationId, string Operator, DateTimeOffset At, bool Passed, IReadOnlyDictionary<string, double> Measurements)` | What happened to one serialized unit at one routing step. |
| `int Sequence` |  |
| `string StepName` |  |
| `string WorkstationId` |  |
| `string Operator` |  |
| `DateTimeOffset At` |  |
| `bool Passed` |  |
| `IReadOnlyDictionary<string, double> Measurements` |  |

## UnitStatus

`enum` in `Automotive.Net.Manufacturing.MES`

Values: `InProcess`, `Completed`, `Scrapped`
