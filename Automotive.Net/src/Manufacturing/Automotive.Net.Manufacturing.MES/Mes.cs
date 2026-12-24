using Automotive.Net.Core.Events;

namespace Automotive.Net.Manufacturing.MES;

public enum UnitStatus { InProcess, Completed, Scrapped }

/// <summary>What happened to one serialized unit at one routing step.</summary>
public sealed record StepRecord(int Sequence, string StepName, string WorkstationId, string Operator, DateTimeOffset At, bool Passed, IReadOnlyDictionary<string, double> Measurements);

/// <summary>A component lot or serial number built into a unit.</summary>
public sealed record ComponentTrace(string ComponentId, string SerialOrLot, int StepSequence, DateTimeOffset At);

/// <summary>A serialized product with its full production history.</summary>
public sealed class ProductUnit
{
    internal readonly List<StepRecord> StepList = [];
    internal readonly List<ComponentTrace> ComponentList = [];

    internal ProductUnit(string serial, string orderId, string productId) => (Serial, OrderId, ProductId) = (serial, orderId, productId);

    public string Serial { get; }
    public string OrderId { get; }
    public string ProductId { get; }
    public UnitStatus Status { get; internal set; }
    public IReadOnlyList<StepRecord> Steps => StepList;
    public IReadOnlyList<ComponentTrace> Components => ComponentList;
}

/// <summary>
/// Shop-floor execution: releases orders, enforces the routing for every serialized unit, records component
/// genealogy and closes orders. Not thread safe; use one instance per line controller.
/// </summary>
public sealed class ManufacturingExecution(IEventBus? events = null, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly Dictionary<string, (ProductionOrder Order, Routing Routing)> _orders = [];
    private readonly Dictionary<string, ProductUnit> _units = [];

    public IReadOnlyCollection<ProductUnit> Units => _units.Values;
    public IEnumerable<ProductionOrder> Orders => _orders.Values.Select(o => o.Order);
    public ProductionOrder Order(string id) => Find(id).Order;
    public ProductUnit Unit(string serial) => _units.TryGetValue(serial, out var u) ? u : throw new KeyNotFoundException($"Unknown serial number '{serial}'.");

    public void Release(ProductionOrder order, Routing routing)
    {
        if (order.Status != ProductionOrderStatus.Planned) throw new InvalidOperationException($"Order {order.Id} is {order.Status}.");
        if (routing.ProductId != order.ProductId || routing.Steps.Count == 0) throw new ArgumentException("The routing does not match the product.", nameof(routing));
        _orders.Add(order.Id, (order with { Status = ProductionOrderStatus.Released }, routing with { Steps = [.. routing.Steps.OrderBy(s => s.Sequence)] }));
    }

    /// <summary>Starts the next unit of an order. Scrapped units may be replaced.</summary>
    public ProductUnit StartUnit(string orderId, string serial)
    {
        var (order, routing) = Find(orderId);
        if (order.Status is not (ProductionOrderStatus.Released or ProductionOrderStatus.InProgress)) throw new InvalidOperationException($"Order {orderId} is {order.Status}.");
        if (_units.Values.Count(u => u.OrderId == orderId && u.Status != UnitStatus.Scrapped) >= order.Quantity) throw new InvalidOperationException($"All units of {orderId} have been started.");
        var unit = new ProductUnit(serial, orderId, order.ProductId);
        _units.Add(serial, unit);
        _orders[orderId] = (order with { Status = ProductionOrderStatus.InProgress }, routing);
        return unit;
    }

    /// <summary>The step a unit has to do next, or null when it has finished.</summary>
    public RoutingStep? NextStep(string serial)
    {
        var unit = Unit(serial);
        return unit.Status != UnitStatus.InProcess ? null : Find(unit.OrderId).Routing.Steps[unit.StepList.Count(s => s.Passed)];
    }

    public void Consume(string serial, string componentId, string serialOrLot)
    {
        var step = NextStep(serial) ?? throw new InvalidOperationException($"Unit {serial} is not in process.");
        Unit(serial).ComponentList.Add(new(componentId, serialOrLot, step.Sequence, _clock.GetUtcNow()));
    }

    /// <summary>Records the next step. A failed step must be repeated, unless the unit is scrapped.</summary>
    public async ValueTask<UnitStatus> CompleteStepAsync(string serial, int sequence, string workstationId, string operatorId, bool passed = true, bool scrap = false,
        IReadOnlyDictionary<string, double>? measurements = null, CancellationToken cancellationToken = default)
    {
        var unit = Unit(serial);
        var next = NextStep(serial) ?? throw new InvalidOperationException($"Unit {serial} is not in process.");
        if (next.Sequence != sequence) throw new InvalidOperationException($"Unit {serial} must do step {next.Sequence} ({next.Name}) next, not step {sequence}.");
        if (scrap && passed) throw new ArgumentException("A passed step cannot scrap the unit.");
        unit.StepList.Add(new(sequence, next.Name, workstationId, operatorId, _clock.GetUtcNow(), passed, measurements ?? new Dictionary<string, double>()));
        var (order, routing) = Find(unit.OrderId);
        if (scrap) (unit.Status, order) = (UnitStatus.Scrapped, order with { Scrap = order.Scrap + 1 });
        else if (passed && unit.StepList.Count(s => s.Passed) == routing.Steps.Count) (unit.Status, order) = (UnitStatus.Completed, order with { Good = order.Good + 1 });
        bool finished = order.Good == order.Quantity;
        _orders[unit.OrderId] = (finished ? order with { Status = ProductionOrderStatus.Completed } : order, routing);
        if (finished && events is not null)
            await events.PublishAsync(new ProductionOrderCompleted(order.Id, order.ProductId, order.Good, order.Scrap), cancellationToken).ConfigureAwait(false);
        return unit.Status;
    }

    /// <summary>Units waiting at each routing step.</summary>
    public IReadOnlyDictionary<string, int> WorkInProcess() =>
        _units.Values.Where(u => u.Status == UnitStatus.InProcess).GroupBy(u => NextStep(u.Serial)!.Name).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>Backward trace for recalls: every unit that contains a component lot, including through sub-assemblies.</summary>
    public IReadOnlyList<ProductUnit> WhereUsed(string serialOrLot)
    {
        var found = new Dictionary<string, ProductUnit>();
        var queue = new Queue<string>([serialOrLot]);
        while (queue.TryDequeue(out var id))
            foreach (var u in _units.Values)
                if (u.ComponentList.Any(c => c.SerialOrLot == id) && found.TryAdd(u.Serial, u)) queue.Enqueue(u.Serial);
        return [.. found.Values.OrderBy(u => u.Serial, StringComparer.Ordinal)];
    }

    /// <summary>First-pass yield: share of finished units that never failed a step.</summary>
    public double FirstPassYield()
    {
        var finished = _units.Values.Where(u => u.Status != UnitStatus.InProcess).ToArray();
        return finished.Length == 0 ? 0 : (double)finished.Count(u => u.StepList.All(s => s.Passed)) / finished.Length;
    }

    private (ProductionOrder Order, Routing Routing) Find(string id) => _orders.TryGetValue(id, out var o) ? o : throw new KeyNotFoundException($"Unknown production order '{id}'.");
}
