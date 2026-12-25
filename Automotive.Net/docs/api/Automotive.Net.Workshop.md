# Automotive.Net.Workshop

[All packages](README.md)

## Booking

`record` in `Automotive.Net.Workshop`

A reserved time in the workshop.

| Member | Description |
|---|---|
| `new Booking(string Id, string VehicleId, string TechnicianId, DateTime Start, TimeSpan Duration, string Reason)` | A reserved time in the workshop. |
| `string Id` |  |
| `string VehicleId` |  |
| `string TechnicianId` |  |
| `DateTime Start` |  |
| `TimeSpan Duration` |  |
| `string Reason` |  |
| `DateTime End` |  |

## BookingCalendar

`class` in `Automotive.Net.Workshop`

Finds free technician time inside opening hours.

| Member | Description |
|---|---|
| `new BookingCalendar(IReadOnlyList<Technician> technicians, TimeOnly opens, TimeOnly closes)` | Finds free technician time inside opening hours. |
| `IReadOnlyList<Booking> Bookings` |  |
| `Booking Book(string vehicleId, string skill, TimeSpan duration, DateTime notBefore, string reason)` | Books the earliest slot of a technician who has the skill. Sundays are closed. |

## Customer

`record` in `Automotive.Net.Workshop`

| Member | Description |
|---|---|
| `new Customer(string Id, string Name, string Phone, string Email = default)` |  |
| `string Id` |  |
| `string Name` |  |
| `string Phone` |  |
| `string Email` |  |

## LaborCatalog

`class` in `Automotive.Net.Workshop`

Standard labour times per component.

| Member | Description |
|---|---|
| `new LaborCatalog(IReadOnlyDictionary<string, ValueTuple<string, double>> times, Money ratePerHour)` | Standard labour times per component. |
| `LaborCatalog Default` |  |
| `Money RatePerHour` |  |
| `LaborLine For(string componentId)` | Unlisted components get one hour of diagnosis. |

## LaborLine

`record` in `Automotive.Net.Workshop`

| Member | Description |
|---|---|
| `new LaborLine(string Description, double Hours, Money RatePerHour)` |  |
| `string Description` |  |
| `double Hours` |  |
| `Money RatePerHour` |  |
| `Money Total` |  |

## PartLine

`record` in `Automotive.Net.Workshop`

| Member | Description |
|---|---|
| `new PartLine(string PartNumber, string Name, int Quantity, Money UnitPrice, bool Reserved)` |  |
| `string PartNumber` |  |
| `string Name` |  |
| `int Quantity` |  |
| `Money UnitPrice` |  |
| `bool Reserved` |  |
| `Money Total` |  |

## ServiceRecord

`record` in `Automotive.Net.Workshop`

A completed service, kept for the life of the vehicle.

| Member | Description |
|---|---|
| `new ServiceRecord(string Id, string VehicleId, DateOnly Date, double OdometerKm, string WorkOrderId, IReadOnlyList<string> Work, IReadOnlyList<string> PartNumbers, Money Total)` | A completed service, kept for the life of the vehicle. |
| `string Id` |  |
| `string VehicleId` |  |
| `DateOnly Date` |  |
| `double OdometerKm` |  |
| `string WorkOrderId` |  |
| `IReadOnlyList<string> Work` |  |
| `IReadOnlyList<string> PartNumbers` |  |
| `Money Total` |  |

## ServiceReport

`static class` in `Automotive.Net.Workshop`

Customer-facing service report.

| Member | Description |
|---|---|
| `string ToMarkdown(WorkOrder o, VehicleInstance vehicle, VehicleDefinition definition, string language = "en")` |  |

## StatusChange

`record` in `Automotive.Net.Workshop`

| Member | Description |
|---|---|
| `new StatusChange(WorkOrderStatus Status, DateTimeOffset At, string By)` |  |
| `WorkOrderStatus Status` |  |
| `DateTimeOffset At` |  |
| `string By` |  |

## Technician

`record` in `Automotive.Net.Workshop`

| Member | Description |
|---|---|
| `new Technician(string Id, string Name, IReadOnlyList<string> Skills)` |  |
| `string Id` |  |
| `string Name` |  |
| `IReadOnlyList<string> Skills` |  |

## WarrantyPolicy

`record` in `Automotive.Net.Workshop`

Warranty terms, for example three years or 100,000 km.

| Member | Description |
|---|---|
| `new WarrantyPolicy(int Months, double MaxKm, IReadOnlyList<string> ExcludedComponents)` | Warranty terms, for example three years or 100,000 km. |
| `int Months` |  |
| `double MaxKm` |  |
| `IReadOnlyList<string> ExcludedComponents` |  |
| `WarrantyPolicy Standard` |  |
| `ValueTuple<bool, string> Check(VehicleInstance vehicle, string componentId, DateOnly date)` |  |

## WorkOrder

`record` in `Automotive.Net.Workshop`

| Member | Description |
|---|---|
| `string Id` |  |
| `string VehicleId` |  |
| `string CustomerId` |  |
| `string DiagnosticSessionId` |  |
| `string TechnicianId` |  |
| `double OdometerKm` |  |
| `WorkOrderStatus Status` |  |
| `IReadOnlyList<WorkRequest> Requests` |  |
| `IReadOnlyList<LaborLine> Labor` |  |
| `IReadOnlyList<PartLine> Parts` |  |
| `IReadOnlyList<StatusChange> History` |  |
| `decimal TaxRate` |  |
| `string Currency` |  |
| `string Notes` |  |
| `Money Subtotal` |  |
| `Money Tax` |  |
| `Money Total` |  |
| `bool WaitingForParts` |  |

## WorkOrderStatus

`enum` in `Automotive.Net.Workshop`

Values: `Draft`, `AwaitingApproval`, `Approved`, `InProgress`, `QualityCheck`, `Completed`, `Invoiced`, `Cancelled`

## WorkRequest

`record` in `Automotive.Net.Workshop`

A problem to work on. Created from a complaint or from a diagnostic recommendation.

| Member | Description |
|---|---|
| `new WorkRequest(string ComponentId, string Description, IReadOnlyList<string> TroubleCodes)` | A problem to work on. Created from a complaint or from a diagnostic recommendation. |
| `string ComponentId` | Used to look up labour time and parts. |
| `string Description` |  |
| `IReadOnlyList<string> TroubleCodes` | Codes that led to the job, if any. |

## WorkshopService

`class` in `Automotive.Net.Workshop`

Creates and moves work orders through the workshop.

| Member | Description |
|---|---|
| `new WorkshopService(PartsCatalog catalog, PartsInventory inventory, IRepository<WorkOrder> orders, IRepository<ServiceRecord> history, LaborCatalog labor = default, IEventBus events = default, TimeProvider clock = default)` | Creates and moves work orders through the workshop. |
| `IReadOnlyList<WorkOrderStatus> NextStatuses(WorkOrderStatus status)` | Statuses an order can move to from `status`. |
| `Task<WorkOrder> OpenAsync(VehicleInstance vehicle, VehicleDefinition definition, string customerId, IEnumerable<WorkRequest> requests, string diagnosticSessionId = default, bool preferAftermarket = false, CancellationToken cancellationToken = default)` | Opens a draft order with labour, fitting parts and stock reservations for each request. |
| `Task<WorkOrder> MoveAsync(string orderId, WorkOrderStatus target, string by, CancellationToken cancellationToken = default)` | Moves an order to its next status. Parts are issued when work starts; history is written on completion. |
| `Task<IReadOnlyList<ServiceRecord>> HistoryAsync(string vehicleId, CancellationToken cancellationToken = default)` |  |
