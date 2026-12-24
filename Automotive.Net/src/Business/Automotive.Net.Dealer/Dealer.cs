using Automotive.Net.Core;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Dealer;

public enum StockStatus { InTransit, Available, Reserved, Sold }

/// <summary>A vehicle in dealer stock.</summary>
public sealed record StockVehicle(string Id, string DefinitionId, string Color, Money Cost, Money ListPrice, DateOnly ReceivedOn, StockStatus Status = StockStatus.Available) : IEntity
{
    public int DaysInStock(DateOnly today) => today.DayNumber - ReceivedOn.DayNumber;
}

/// <summary>Stock with reservation rules and ageing discounts.</summary>
public sealed class DealerStock
{
    private readonly Dictionary<string, StockVehicle> _vehicles = [];
    public IReadOnlyCollection<StockVehicle> Vehicles => _vehicles.Values;

    public void Add(StockVehicle vehicle) => _vehicles.Add(vehicle.Id, vehicle);
    public StockVehicle Reserve(string id) => Change(id, StockStatus.Available, StockStatus.Reserved);
    public StockVehicle CancelReservation(string id) => Change(id, StockStatus.Reserved, StockStatus.Available);
    public StockVehicle Sell(string id) => Change(id, StockStatus.Reserved, StockStatus.Sold);

    /// <summary>Suggested discount: 1 % for every 30 days beyond 60, up to 8 %, but never below cost plus 2 %.</summary>
    public static Money SuggestedPrice(StockVehicle v, DateOnly today)
    {
        decimal discount = Math.Clamp((v.DaysInStock(today) - 60) / 30, 0, 8) / 100m;
        var price = v.ListPrice * (1 - discount);
        var floor = v.Cost * 1.02m;
        return (price.CompareTo(floor) < 0 ? floor : price).Rounded();
    }

    private StockVehicle Change(string id, StockStatus from, StockStatus to)
    {
        if (!_vehicles.TryGetValue(id, out var v)) throw new KeyNotFoundException($"Unknown stock vehicle '{id}'.");
        if (v.Status != from) throw new InvalidOperationException($"Vehicle {id} is {v.Status}, expected {from}.");
        return _vehicles[id] = v with { Status = to };
    }
}

public sealed record Installment(int Month, Money Payment, Money Principal, Money Interest, Money Balance);

/// <summary>Annuity loan with equal monthly payments.</summary>
public sealed record FinancePlan(Money Principal, decimal AnnualRate, int Months, Money MonthlyPayment, IReadOnlyList<Installment> Schedule)
{
    public Money TotalInterest => Schedule.Aggregate(Money.Zero(Principal.Currency), (a, i) => a + i.Interest);

    public static FinancePlan Create(Money principal, decimal annualRate, int months)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(months);
        ArgumentOutOfRangeException.ThrowIfNegative(annualRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(principal.Amount);
        decimal r = annualRate / 12;
        decimal factor = 1;
        for (int i = 0; i < months; i++) factor *= 1 + r;
        var payment = new Money(r == 0 ? principal.Amount / months : principal.Amount * r * factor / (factor - 1), principal.Currency).Rounded();
        var schedule = new List<Installment>(months);
        var balance = principal;
        for (int m = 1; m <= months; m++)
        {
            var interest = (balance * r).Rounded();
            // The last payment absorbs rounding so that the balance ends at exactly zero.
            var due = m == months ? balance + interest : payment;
            var part = due - interest;
            balance -= part;
            schedule.Add(new(m, due, part, interest, balance));
        }
        return new(principal, annualRate, months, payment, schedule);
    }
}

public enum VehicleCondition { Excellent, Good, Fair, Poor }

/// <summary>Trade-in valuation from age, mileage and condition.</summary>
public static class TradeInValuation
{
    public static Money Estimate(Money newPrice, VehicleDefinition definition, double odometerKm, int ageYears, VehicleCondition condition, double? healthScore = null)
    {
        // First-year drop, then a yearly rate; battery electric vehicles currently lose value faster.
        double yearly = definition.Powertrain == PowertrainKind.BatteryElectric ? 0.16 : definition.Powertrain == PowertrainKind.Hybrid ? 0.10 : 0.11;
        double value = ageYears <= 0 ? 0.92 : 0.82 * Math.Pow(1 - yearly, ageYears - 1);
        double expectedKm = Math.Max(1, ageYears) * 15_000;
        value *= Math.Clamp(1 - (odometerKm - expectedKm) / 1_000_000 * 1.5, 0.75, 1.08);
        value *= condition switch { VehicleCondition.Excellent => 1.04, VehicleCondition.Good => 1, VehicleCondition.Fair => 0.90, _ => 0.76 };
        if (healthScore is { } h) value *= 0.85 + 0.15 * h / 100;
        return new Money(Math.Round(newPrice.Amount * (decimal)Math.Max(0.05, value), 0), newPrice.Currency);
    }
}

public sealed record QuoteOption(string Name, Money Price);

/// <summary>Price quotation with options, discount, trade-in, tax and optional financing.</summary>
public sealed record Quotation(string Id, string CustomerId, StockVehicle Vehicle, IReadOnlyList<QuoteOption> Options, decimal DiscountPercent, Money TradeIn, decimal TaxRate, DateOnly ValidUntil) : IEntity
{
    public Money BeforeTax => (Options.Aggregate(Vehicle.ListPrice, (a, o) => a + o.Price) * (1 - DiscountPercent / 100)).Rounded();
    public Money Tax => (BeforeTax * TaxRate).Rounded();
    public Money Payable => BeforeTax + Tax - TradeIn;
    public Money Margin => BeforeTax - Vehicle.Cost;
    public FinancePlan Finance(decimal downPaymentShare, decimal annualRate, int months) => FinancePlan.Create((Payable * (1 - downPaymentShare)).Rounded(), annualRate, months);
}

public enum LeadStage { New, Contacted, TestDrive, Negotiation, Won, Lost }

public sealed record Lead(string Id, string CustomerName, string DefinitionId, LeadStage Stage, Money Value, DateOnly LastContact) : IEntity;

/// <summary>Sales funnel figures.</summary>
public static class SalesPipeline
{
    private static double Probability(LeadStage s) => s switch { LeadStage.New => 0.08, LeadStage.Contacted => 0.18, LeadStage.TestDrive => 0.42, LeadStage.Negotiation => 0.68, LeadStage.Won => 1, _ => 0 };

    /// <summary>Expected revenue: value times the usual win rate of the stage.</summary>
    public static Money Forecast(IEnumerable<Lead> leads, string currency = "IDR") =>
        leads.Aggregate(Money.Zero(currency), (sum, l) => sum + l.Value * (decimal)Probability(l.Stage)).Rounded();

    public static IReadOnlyDictionary<LeadStage, int> Funnel(IEnumerable<Lead> leads) => leads.GroupBy(l => l.Stage).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>Open leads without contact for a number of days, most valuable first.</summary>
    public static IReadOnlyList<Lead> NeedsFollowUp(IEnumerable<Lead> leads, DateOnly today, int days = 7) =>
        [.. leads.Where(l => l.Stage < LeadStage.Won && today.DayNumber - l.LastContact.DayNumber >= days).OrderByDescending(l => l.Value.Amount * (decimal)Probability(l.Stage))];
}
