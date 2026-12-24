# Automotive.Net.Parts

[All packages](README.md)

## FitmentRule

`record` in `Automotive.Net.Parts`

States which vehicles a part fits. Null fields match everything.

| Member | Description |
|---|---|
| `new FitmentRule(string PartNumber, string Make = default, string Model = default, int? FromYear = default, int? ToYear = default, string EngineCode = default, PowertrainKind? Powertrain = default, bool Excludes = false)` | States which vehicles a part fits. Null fields match everything. |
| `string PartNumber` |  |
| `string Make` |  |
| `string Model` |  |
| `int? FromYear` |  |
| `int? ToYear` |  |
| `string EngineCode` |  |
| `PowertrainKind? Powertrain` |  |
| `bool Excludes` |  |
| `bool Matches(VehicleDefinition v)` |  |

## Part

`record` in `Automotive.Net.Parts`

A sellable part.

| Member | Description |
|---|---|
| `new Part(string PartNumber, string Name, string ComponentId, PartSource Source, Money Price, string SupersededBy = default, string InterchangeGroup = default, string SupplierId = default)` | A sellable part. |
| `string PartNumber` |  |
| `string Name` |  |
| `string ComponentId` | The function it serves, matching diagnostic and BOM component ids. |
| `PartSource Source` |  |
| `Money Price` |  |
| `string SupersededBy` | Newer part number that replaces this one. |
| `string InterchangeGroup` | Parts in the same group fit in place of each other. |
| `string SupplierId` |  |
| `string Id` |  |

## PartSource

`enum` in `Automotive.Net.Parts`

Values: `Oem`, `Aftermarket`

## PartsCatalog

`class` in `Automotive.Net.Parts`

Parts, supersession and vehicle compatibility.

| Member | Description |
|---|---|
| `new PartsCatalog(IEnumerable<Part> parts, IEnumerable<FitmentRule> rules)` |  |
| `IReadOnlyCollection<Part> Parts` |  |
| `Part Get(string partNumber)` |  |
| `Part Current(string partNumber)` | Follows the supersession chain to the part number sold today. |
| `bool Fits(string partNumber, VehicleDefinition vehicle)` | A part fits when at least one rule matches and no exclusion does. Parts without rules fit nothing. |
| `IReadOnlyList<Part> Find(VehicleDefinition vehicle, string componentId)` | Current parts for a component of a vehicle, OEM first and then by price. Obsolete numbers resolve to their successor. |
| `IReadOnlyList<Part> Alternatives(string partNumber, VehicleDefinition vehicle)` | Other parts of the same interchange group that also fit the vehicle. |

## PartsInventory

`class` in `Automotive.Net.Parts`

Stock by part and location with reservations.

| Member | Description |
|---|---|
| `new PartsInventory(IEventBus events = default)` | Stock by part and location with reservations. |
| `int OnHand(string partNumber)` |  |
| `int Available(string partNumber)` |  |
| `IReadOnlyDictionary<string, int> Locations(string partNumber)` |  |
| `void Receive(string partNumber, string location, int quantity)` |  |
| `bool TryReserve(string partNumber, int quantity, string reference)` | Holds stock for a work order. Returns false when not enough is available. |
| `void ReleaseReservations(string reference)` |  |
| `ValueTask ConsumeAsync(string partNumber, int quantity, string reference, CancellationToken cancellationToken = default)` | Issues parts, using the reservation of the same reference first. |
| `IReadOnlyList<PurchaseSuggestion> SuggestPurchases(PartsCatalog catalog, IReadOnlyDictionary<string, StockPolicy> policies)` | Parts whose available stock is at or below the reorder point. |

## PurchaseSuggestion

`record` in `Automotive.Net.Parts`

| Member | Description |
|---|---|
| `new PurchaseSuggestion(string PartNumber, int Quantity, int OnHand, double ReorderPoint)` |  |
| `string PartNumber` |  |
| `int Quantity` |  |
| `int OnHand` |  |
| `double ReorderPoint` |  |

## SamplePartsCatalog

`static class` in `Automotive.Net.Parts`

Demo catalogue for the reference vehicles. Prices are illustrative.

| Member | Description |
|---|---|
| `PartsCatalog Create()` |  |

## StockPolicy

`record` in `Automotive.Net.Parts`

Stock policy of one part.

| Member | Description |
|---|---|
| `new StockPolicy(double DailyDemand, double DemandDeviation, double LeadTimeDays, decimal OrderCost, double AnnualHoldingRate = 0.22, double ServiceZ = 1.65)` | Stock policy of one part. |
| `double DailyDemand` |  |
| `double DemandDeviation` |  |
| `double LeadTimeDays` |  |
| `decimal OrderCost` |  |
| `double AnnualHoldingRate` |  |
| `double ServiceZ` |  |
| `double SafetyStock` |  |
| `double ReorderPoint` |  |
| `int OrderQuantity(Money unitPrice)` | Economic order quantity. |
