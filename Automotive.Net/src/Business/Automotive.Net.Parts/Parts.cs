using Automotive.Net.Core;
using Automotive.Net.Core.Events;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Parts;

public enum PartSource { Oem, Aftermarket }

/// <summary>A sellable part.</summary>
/// <param name="ComponentId">The function it serves, matching diagnostic and BOM component ids.</param>
/// <param name="SupersededBy">Newer part number that replaces this one.</param>
/// <param name="InterchangeGroup">Parts in the same group fit in place of each other.</param>
public sealed record Part(string PartNumber, string Name, string ComponentId, PartSource Source, Money Price, string? SupersededBy = null, string? InterchangeGroup = null, string? SupplierId = null) : IEntity
{
    public string Id => PartNumber;
}

/// <summary>States which vehicles a part fits. Null fields match everything.</summary>
public sealed record FitmentRule(string PartNumber, string? Make = null, string? Model = null, int? FromYear = null, int? ToYear = null, string? EngineCode = null, PowertrainKind? Powertrain = null, bool Excludes = false)
{
    public bool Matches(VehicleDefinition v) =>
        (Make is null || Make.Equals(v.Make, StringComparison.OrdinalIgnoreCase)) && (Model is null || Model.Equals(v.Model, StringComparison.OrdinalIgnoreCase))
        && (FromYear is null || v.ModelYear >= FromYear) && (ToYear is null || v.ModelYear <= ToYear)
        && (EngineCode is null || EngineCode.Equals(v.Engine?.Code, StringComparison.OrdinalIgnoreCase)) && (Powertrain is null || Powertrain == v.Powertrain);
}

/// <summary>Parts, supersession and vehicle compatibility.</summary>
public sealed class PartsCatalog
{
    private readonly Dictionary<string, Part> _parts = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILookup<string, FitmentRule> _rules;

    public PartsCatalog(IEnumerable<Part> parts, IEnumerable<FitmentRule> rules)
    {
        foreach (var p in parts) _parts.Add(p.PartNumber, p);
        _rules = rules.ToLookup(r => r.PartNumber, StringComparer.OrdinalIgnoreCase);
        foreach (var p in _parts.Values) _ = Current(p.PartNumber); // detects broken or circular supersession early
    }

    public IReadOnlyCollection<Part> Parts => _parts.Values;
    public Part Get(string partNumber) => _parts.TryGetValue(partNumber, out var p) ? p : throw new KeyNotFoundException($"Unknown part number '{partNumber}'.");

    /// <summary>Follows the supersession chain to the part number sold today.</summary>
    public Part Current(string partNumber)
    {
        var part = Get(partNumber);
        for (int hops = 0; part.SupersededBy is { } next; hops++)
        {
            if (hops > _parts.Count) throw new InvalidOperationException($"The supersession chain of {partNumber} is circular.");
            part = Get(next);
        }
        return part;
    }

    /// <summary>A part fits when at least one rule matches and no exclusion does. Parts without rules fit nothing.</summary>
    public bool Fits(string partNumber, VehicleDefinition vehicle)
    {
        var rules = _rules[partNumber];
        return rules.Any(r => !r.Excludes && r.Matches(vehicle)) && !rules.Any(r => r.Excludes && r.Matches(vehicle));
    }

    /// <summary>Current parts for a component of a vehicle, OEM first and then by price. Obsolete numbers resolve to their successor.</summary>
    public IReadOnlyList<Part> Find(VehicleDefinition vehicle, string componentId) =>
        [.. _parts.Values.Where(p => p.ComponentId == componentId && Fits(p.PartNumber, vehicle)).Select(p => Current(p.PartNumber)).DistinctBy(p => p.PartNumber)
            .OrderBy(p => p.Source).ThenBy(p => p.Price.Amount)];

    /// <summary>Other parts of the same interchange group that also fit the vehicle.</summary>
    public IReadOnlyList<Part> Alternatives(string partNumber, VehicleDefinition vehicle) => Get(partNumber) is { InterchangeGroup: { } group }
        ? [.. _parts.Values.Where(p => p.InterchangeGroup == group && p.SupersededBy is null && !p.PartNumber.Equals(partNumber, StringComparison.OrdinalIgnoreCase) && Fits(p.PartNumber, vehicle)).OrderBy(p => p.Price.Amount)] : [];
}

/// <summary>Stock policy of one part.</summary>
public sealed record StockPolicy(double DailyDemand, double DemandDeviation, double LeadTimeDays, decimal OrderCost, double AnnualHoldingRate = 0.22, double ServiceZ = 1.65)
{
    public double SafetyStock => ServiceZ * DemandDeviation * Math.Sqrt(LeadTimeDays);
    public double ReorderPoint => DailyDemand * LeadTimeDays + SafetyStock;
    /// <summary>Economic order quantity.</summary>
    public int OrderQuantity(Money unitPrice) => Math.Max(1, (int)Math.Ceiling(Math.Sqrt(2 * DailyDemand * 365 * (double)OrderCost / ((double)unitPrice.Amount * AnnualHoldingRate))));
}

public sealed record PurchaseSuggestion(string PartNumber, int Quantity, int OnHand, double ReorderPoint);

/// <summary>Stock by part and location with reservations.</summary>
public sealed class PartsInventory(IEventBus? events = null)
{
    private readonly Lock _gate = new();
    private readonly Dictionary<(string Part, string Location), int> _stock = [];
    private readonly Dictionary<(string Part, string Reference), int> _reserved = [];

    public int OnHand(string partNumber) { lock (_gate) return _stock.Where(s => s.Key.Part == partNumber).Sum(s => s.Value); }
    public int Available(string partNumber) { lock (_gate) return AvailableCore(partNumber); }
    public IReadOnlyDictionary<string, int> Locations(string partNumber) { lock (_gate) return _stock.Where(s => s.Key.Part == partNumber && s.Value > 0).ToDictionary(s => s.Key.Location, s => s.Value); }

    public void Receive(string partNumber, string location, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        lock (_gate) _stock[(partNumber, location)] = _stock.GetValueOrDefault((partNumber, location)) + quantity;
    }

    /// <summary>Holds stock for a work order. Returns false when not enough is available.</summary>
    public bool TryReserve(string partNumber, int quantity, string reference)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        lock (_gate)
        {
            if (AvailableCore(partNumber) < quantity) return false;
            _reserved[(partNumber, reference)] = _reserved.GetValueOrDefault((partNumber, reference)) + quantity;
            return true;
        }
    }

    public void ReleaseReservations(string reference)
    {
        lock (_gate) foreach (var key in _reserved.Keys.Where(k => k.Reference == reference).ToArray()) _reserved.Remove(key);
    }

    /// <summary>Issues parts, using the reservation of the same reference first.</summary>
    public async ValueTask ConsumeAsync(string partNumber, int quantity, string reference, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        lock (_gate)
        {
            int own = _reserved.GetValueOrDefault((partNumber, reference));
            if (AvailableCore(partNumber) + own < quantity) throw new InvalidOperationException($"Only {AvailableCore(partNumber) + own} of {partNumber} available, {quantity} requested.");
            if (own > quantity) _reserved[(partNumber, reference)] = own - quantity; else _reserved.Remove((partNumber, reference));
            int left = quantity;
            foreach (var key in _stock.Keys.Where(k => k.Part == partNumber).OrderBy(k => k.Location, StringComparer.Ordinal).ToArray())
            {
                int take = Math.Min(left, _stock[key]);
                _stock[key] -= take;
                left -= take;
            }
        }
        if (events is not null) await events.PublishAsync(new PartConsumed(partNumber, quantity, reference), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Parts whose available stock is at or below the reorder point.</summary>
    public IReadOnlyList<PurchaseSuggestion> SuggestPurchases(PartsCatalog catalog, IReadOnlyDictionary<string, StockPolicy> policies) =>
        [.. policies.Select(p => (p.Key, p.Value, Available: Available(p.Key))).Where(x => x.Available <= x.Value.ReorderPoint)
            .Select(x => new PurchaseSuggestion(catalog.Current(x.Key).PartNumber, x.Value.OrderQuantity(catalog.Current(x.Key).Price), OnHand(x.Key), x.Value.ReorderPoint))];

    private int AvailableCore(string part) => _stock.Where(s => s.Key.Part == part).Sum(s => s.Value) - _reserved.Where(r => r.Key.Part == part).Sum(r => r.Value);
}

/// <summary>Demo catalogue for the reference vehicles. Prices are illustrative.</summary>
public static class SamplePartsCatalog
{
    public static PartsCatalog Create() => new(
    [
        P("GRV-IGN-1510", "Ignition coil", "ignition", 485_000, group: "coil-gg15"), P("GRV-IGN-1505", "Ignition coil (early)", "ignition", 460_000, by: "GRV-IGN-1510"),
        P("AFT-IGN-774", "Ignition coil, aftermarket", "ignition", 295_000, PartSource.Aftermarket, group: "coil-gg15"),
        P("GRV-CLG-2201", "Thermostat with housing", "cooling", 390_000), P("GRV-CLG-3302", "Thermostat, diesel", "cooling", 640_000),
        P("GRV-ALT-0900", "Alternator 110 A", "charging", 2_850_000, group: "alt-110"), P("AFT-ALT-220", "Alternator 110 A, remanufactured", "charging", 1_690_000, PartSource.Aftermarket, group: "alt-110"),
        P("GRV-INT-0045", "Intake manifold gasket set", "intake", 215_000), P("GRV-CAT-1500", "Catalytic converter", "catalyst", 7_900_000),
        P("GRV-WSS-0110", "Wheel speed sensor, front", "wheel-speed-sensor", 540_000), P("GRV-FLT-0010", "Oil filter", "oil-filter", 58_000), P("GRV-BRK-0420", "Front brake pad set", "brake-pads", 620_000),
    ],
    [
        new("GRV-IGN-1510", "Gravi", EngineCode: "GG15"), new("GRV-IGN-1505", "Gravi", EngineCode: "GG15", ToYear: 2024), new("AFT-IGN-774", "Gravi", EngineCode: "GG15"),
        new("GRV-CLG-2201", "Gravi", EngineCode: "GG15"), new("GRV-CLG-3302", "Gravi", EngineCode: "GD40"),
        new("GRV-ALT-0900", "Gravi", EngineCode: "GG15"), new("GRV-ALT-0900", "Gravi", Powertrain: PowertrainKind.Hybrid, Excludes: true), new("AFT-ALT-220", "Gravi", Model: "Sedan 1.5"),
        new("GRV-INT-0045", "Gravi", EngineCode: "GG15"), new("GRV-CAT-1500", "Gravi", Model: "Sedan 1.5"),
        new("GRV-WSS-0110", "Gravi", Model: "Sedan 1.5"), new("GRV-WSS-0110", "Gravi", Model: "e-Hatch 50"), new("GRV-FLT-0010", "Gravi", EngineCode: "GG15"), new("GRV-BRK-0420", "Gravi", Model: "Sedan 1.5"),
    ]);

    private static Part P(string number, string name, string component, decimal price, PartSource source = PartSource.Oem, string? by = null, string? group = null) =>
        new(number, name, component, source, Money.Idr(price), by, group);
}
