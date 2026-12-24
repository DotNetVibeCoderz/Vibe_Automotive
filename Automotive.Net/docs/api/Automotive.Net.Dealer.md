# Automotive.Net.Dealer

[All packages](README.md)

## DealerStock

`class` in `Automotive.Net.Dealer`

Stock with reservation rules and ageing discounts.

| Member | Description |
|---|---|
| `IReadOnlyCollection<StockVehicle> Vehicles` |  |
| `void Add(StockVehicle vehicle)` |  |
| `StockVehicle Reserve(string id)` |  |
| `StockVehicle CancelReservation(string id)` |  |
| `StockVehicle Sell(string id)` |  |
| `Money SuggestedPrice(StockVehicle v, DateOnly today)` | Suggested discount: 1 % for every 30 days beyond 60, up to 8 %, but never below cost plus 2 %. |

## FinancePlan

`record` in `Automotive.Net.Dealer`

Annuity loan with equal monthly payments.

| Member | Description |
|---|---|
| `new FinancePlan(Money Principal, decimal AnnualRate, int Months, Money MonthlyPayment, IReadOnlyList<Installment> Schedule)` | Annuity loan with equal monthly payments. |
| `Money Principal` |  |
| `decimal AnnualRate` |  |
| `int Months` |  |
| `Money MonthlyPayment` |  |
| `IReadOnlyList<Installment> Schedule` |  |
| `Money TotalInterest` |  |
| `FinancePlan Create(Money principal, decimal annualRate, int months)` |  |

## Installment

`record` in `Automotive.Net.Dealer`

| Member | Description |
|---|---|
| `new Installment(int Month, Money Payment, Money Principal, Money Interest, Money Balance)` |  |
| `int Month` |  |
| `Money Payment` |  |
| `Money Principal` |  |
| `Money Interest` |  |
| `Money Balance` |  |

## Lead

`record` in `Automotive.Net.Dealer`

| Member | Description |
|---|---|
| `new Lead(string Id, string CustomerName, string DefinitionId, LeadStage Stage, Money Value, DateOnly LastContact)` |  |
| `string Id` |  |
| `string CustomerName` |  |
| `string DefinitionId` |  |
| `LeadStage Stage` |  |
| `Money Value` |  |
| `DateOnly LastContact` |  |

## LeadStage

`enum` in `Automotive.Net.Dealer`

Values: `New`, `Contacted`, `TestDrive`, `Negotiation`, `Won`, `Lost`

## Quotation

`record` in `Automotive.Net.Dealer`

Price quotation with options, discount, trade-in, tax and optional financing.

| Member | Description |
|---|---|
| `new Quotation(string Id, string CustomerId, StockVehicle Vehicle, IReadOnlyList<QuoteOption> Options, decimal DiscountPercent, Money TradeIn, decimal TaxRate, DateOnly ValidUntil)` | Price quotation with options, discount, trade-in, tax and optional financing. |
| `string Id` |  |
| `string CustomerId` |  |
| `StockVehicle Vehicle` |  |
| `IReadOnlyList<QuoteOption> Options` |  |
| `decimal DiscountPercent` |  |
| `Money TradeIn` |  |
| `decimal TaxRate` |  |
| `DateOnly ValidUntil` |  |
| `Money BeforeTax` |  |
| `Money Tax` |  |
| `Money Payable` |  |
| `Money Margin` |  |
| `FinancePlan Finance(decimal downPaymentShare, decimal annualRate, int months)` |  |

## QuoteOption

`record` in `Automotive.Net.Dealer`

| Member | Description |
|---|---|
| `new QuoteOption(string Name, Money Price)` |  |
| `string Name` |  |
| `Money Price` |  |

## SalesPipeline

`static class` in `Automotive.Net.Dealer`

Sales funnel figures.

| Member | Description |
|---|---|
| `Money Forecast(IEnumerable<Lead> leads, string currency = "IDR")` | Expected revenue: value times the usual win rate of the stage. |
| `IReadOnlyDictionary<LeadStage, int> Funnel(IEnumerable<Lead> leads)` |  |
| `IReadOnlyList<Lead> NeedsFollowUp(IEnumerable<Lead> leads, DateOnly today, int days = 7)` | Open leads without contact for a number of days, most valuable first. |

## StockStatus

`enum` in `Automotive.Net.Dealer`

Values: `InTransit`, `Available`, `Reserved`, `Sold`

## StockVehicle

`record` in `Automotive.Net.Dealer`

A vehicle in dealer stock.

| Member | Description |
|---|---|
| `new StockVehicle(string Id, string DefinitionId, string Color, Money Cost, Money ListPrice, DateOnly ReceivedOn, StockStatus Status = Available)` | A vehicle in dealer stock. |
| `string Id` |  |
| `string DefinitionId` |  |
| `string Color` |  |
| `Money Cost` |  |
| `Money ListPrice` |  |
| `DateOnly ReceivedOn` |  |
| `StockStatus Status` |  |
| `int DaysInStock(DateOnly today)` |  |

## TradeInValuation

`static class` in `Automotive.Net.Dealer`

Trade-in valuation from age, mileage and condition.

| Member | Description |
|---|---|
| `Money Estimate(Money newPrice, VehicleDefinition definition, double odometerKm, int ageYears, VehicleCondition condition, double? healthScore = default)` |  |

## VehicleCondition

`enum` in `Automotive.Net.Dealer`

Values: `Excellent`, `Good`, `Fair`, `Poor`
