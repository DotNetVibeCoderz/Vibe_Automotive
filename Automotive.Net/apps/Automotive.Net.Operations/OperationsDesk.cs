using Automotive.Net.Adapters.Sqlite;
using Automotive.Net.Core;
using Automotive.Net.Fleet;
using Automotive.Net.Manufacturing;
using Automotive.Net.Manufacturing.MES;
using Automotive.Net.Parts;
using Automotive.Net.Vehicles;
using Automotive.Net.Workshop;

namespace Automotive.Net.Operations;

/// <summary>Stock of one part, saved after every change.</summary>
public sealed record StockLevel(string Id, int OnHand) : IEntity;

/// <summary>The last time a maintenance task was done.</summary>
public sealed record MaintenanceEntry(string Id, MaintenanceState State) : IEntity;

public enum FactoryAction { Release, Start, Complete }

/// <summary>One change on the shop floor. The factory state is rebuilt by repeating these in order.</summary>
public sealed record FactoryEntry(string Id, DateTimeOffset At, FactoryAction Action, string OrderId, string Serial = "", string Item = "", int Number = 0, bool Passed = true, bool Scrap = false, string By = "") : IEntity;

public sealed record FleetRow(VehicleInstance Vehicle, VehicleDefinition Definition, IReadOnlyList<MaintenanceForecast> Plan, IReadOnlyList<ServiceRecord> History);

/// <summary>The application service behind the workshop, factory and fleet pages. It connects the domains, which do not know each other.</summary>
public sealed class OperationsDesk : IDisposable
{
    /// <summary>Component of the workshop catalogue for each fleet maintenance task.</summary>
    private static readonly Dictionary<string, string> TaskComponents = new()
    {
        ["Engine oil and filter"] = "oil-filter", ["Brake inspection"] = "brake-pads", ["Coolant change"] = "cooling", ["Tyre rotation"] = "tyres",
    };

    public static IReadOnlyList<string> Components { get; } = ["ignition", "cooling", "charging", "intake", "catalyst", "wheel-speed-sensor", "oil-filter", "brake-pads"];

    public static Routing BatteryRouting { get; } = new("Battery pack 50 kWh",
        [new(10, "Stack modules", "assembly", 9), new(20, "Weld busbars", "welding", 6), new(30, "Leak test", "test", 4), new(40, "End-of-line test", "test", 12)]);

    private readonly SqliteStore _store;
    private readonly TimeProvider _clock;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly PartsInventory _inventory = new();
    private readonly IRepository<WorkOrder> _orders;
    private readonly IRepository<ServiceRecord> _services;
    private readonly WorkshopService _workshop;
    private readonly ReplayClock _factoryClock;
    private readonly ManufacturingExecution _factory;
    private long _entries;

    private OperationsDesk(SqliteStore store, TimeProvider clock)
    {
        (_store, _clock, _factoryClock) = (store, clock, new(clock));
        (_orders, _services) = (store.Repository<WorkOrder>(), store.Repository<ServiceRecord>());
        _workshop = new(Catalog, _inventory, _orders, _services, clock: clock);
        _factory = new(clock: _factoryClock);
    }

    /// <summary>Raised after every change, so that every open page can refresh.</summary>
    public event Action? Changed;

    public People People { get; private set; } = null!;
    public PartsCatalog Catalog { get; } = SamplePartsCatalog.Create();

    public static async Task<OperationsDesk> OpenAsync(string database, bool sampleData, TimeProvider? clock = null)
    {
        var desk = new OperationsDesk(new(database), clock ?? TimeProvider.System);
        await desk.LoadAsync(sampleData);
        return desk;
    }

    private async Task LoadAsync(bool sampleData)
    {
        var accounts = _store.Repository<Account>();
        People = new(accounts, await All(accounts), _clock);
        var vehicles = _store.Repository<VehicleInstance>();
        if (sampleData && (await All(vehicles)).Count == 0) await SeedAsync(vehicles);
        foreach (var level in await All(_store.Repository<StockLevel>())) if (level.OnHand > 0) _inventory.Receive(level.Id, "main", level.OnHand);
        // Reservations live in the open orders.
        foreach (var o in await All(_orders))
            if (o.Status is WorkOrderStatus.Draft or WorkOrderStatus.AwaitingApproval or WorkOrderStatus.Approved)
                foreach (var p in o.Parts.Where(p => p.Reserved)) _inventory.TryReserve(p.PartNumber, p.Quantity, o.Id);
        foreach (var e in await All(_store.Repository<FactoryEntry>()))
        {
            _factoryClock.Fixed = e.At;
            await ApplyAsync(e);
            _entries = long.Parse(e.Id, System.Globalization.CultureInfo.InvariantCulture);
        }
        _factoryClock.Fixed = null;
    }

    private async Task SeedAsync(IRepository<VehicleInstance> vehicles)
    {
        var today = Today;
        (string Plate, string Model, string Code, double Km, int Months)[] fleet =
            [("B 1204 KZT", "gravi-sedan-15", "GR15S", 41_200, 14), ("B 1377 KZT", "gravi-sedan-15", "GR15S", 18_650, 7), ("B 9021 TEN", "gravi-truck-8t", "GT80D", 96_400, 19), ("D 4410 AEV", "gravi-ev-hatch", "GE50H", 12_300, 5)];
        for (int i = 0; i < fleet.Length; i++)
        {
            var (plate, model, code, km, months) = fleet[i];
            var definition = VehicleCatalog.Get(model);
            var built = today.AddMonths(-months);
            var vehicle = new VehicleInstance { Id = $"V-{i + 1}", DefinitionId = definition.Id, Vin = Vin.Create("MHK", code, built.Year, $"J{i + 101:000000}"), PlateNumber = plate, OdometerKm = km, BuiltOn = built };
            await vehicles.SaveAsync(vehicle);
            // Last serviced about four months ago, so the plan shows both due and later work.
            foreach (var task in MaintenancePlanner.StandardTasks)
                await _store.Repository<MaintenanceEntry>().SaveAsync(new($"{vehicle.Id}|{task.Name}", new(vehicle.Id, task.Name, Math.Max(0, km - 6_500), today.AddMonths(-Math.Min(4, months)))));
        }
        foreach (var part in Catalog.Parts.Where(p => p.SupersededBy is null)) await _store.Repository<StockLevel>().SaveAsync(new(part.PartNumber, part.ComponentId == "catalyst" ? 0 : 3));
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    // Workshop

    public Task<IReadOnlyList<WorkOrder>> WorkOrdersAsync() => All(_orders);

    public async Task<VehicleInstance> VehicleAsync(string id) => await _store.Repository<VehicleInstance>().FindAsync(id) ?? throw new KeyNotFoundException($"Unknown vehicle '{id}'.");

    public Task<IReadOnlyList<VehicleInstance>> VehiclesAsync() => All(_store.Repository<VehicleInstance>());

    public Task<WorkOrder> OpenOrderAsync(string vehicleId, string component, string complaint) => Change(async () =>
    {
        if (string.IsNullOrWhiteSpace(complaint)) throw new ArgumentException("Describe the complaint first.");
        var vehicle = await VehicleAsync(vehicleId);
        return await _workshop.OpenAsync(vehicle, VehicleCatalog.Get(vehicle.DefinitionId), vehicle.OwnerId ?? "fleet", [new(component, complaint.Trim(), [])]);
    });

    public Task<WorkOrder> MoveOrderAsync(string orderId, WorkOrderStatus target, string by) => Change(async () =>
    {
        var order = await _workshop.MoveAsync(orderId, target, by);
        if (target == WorkOrderStatus.InProgress) foreach (var p in order.Parts) await SaveStockAsync(p.PartNumber);
        if (target == WorkOrderStatus.Completed)
            foreach (var r in order.Requests.Where(r => TaskComponents.ContainsKey(r.Description)))
                await _store.Repository<MaintenanceEntry>().SaveAsync(new($"{order.VehicleId}|{r.Description}", new(order.VehicleId, r.Description, order.OdometerKm, Today)));
        return order;
    });

    public Task ReceivePartAsync(string partNumber, int quantity) => Change(async () =>
    {
        _inventory.Receive(Catalog.Get(partNumber).PartNumber, "main", quantity);
        await SaveStockAsync(partNumber);
        return true;
    });

    public int Available(string partNumber) => _inventory.Available(partNumber);
    private ValueTask SaveStockAsync(string part) => _store.Repository<StockLevel>().SaveAsync(new(part, _inventory.OnHand(part)));

    // Fleet

    public async Task<IReadOnlyList<FleetRow>> FleetAsync()
    {
        var states = (await All(_store.Repository<MaintenanceEntry>())).Select(e => e.State).ToArray();
        var services = (await All(_services)).ToLookup(s => s.VehicleId);
        return [.. (await VehiclesAsync()).Select(v =>
        {
            double perDay = v.OdometerKm / Math.Max(1, Today.DayNumber - v.BuiltOn.DayNumber);
            var definition = VehicleCatalog.Get(v.DefinitionId);
            var tasks = MaintenancePlanner.StandardTasks.Where(t => definition.Engine is not null || t.Name != "Engine oil and filter").ToArray();
            return new FleetRow(v, definition, MaintenancePlanner.Plan(v, perDay, tasks, states, Today), [.. services[v.Id].OrderByDescending(s => s.Date)]);
        }).OrderBy(r => r.Plan[0].DueDate)];
    }

    public Task UpdateOdometerAsync(string vehicleId, double km) => Change(async () =>
    {
        await _store.Repository<VehicleInstance>().SaveAsync((await VehicleAsync(vehicleId)).WithOdometer(km));
        return true;
    });

    /// <summary>Sends a planned fleet service to the workshop. Completing the order restarts its interval.</summary>
    public async Task<WorkOrder> BookServiceAsync(string vehicleId, string task)
    {
        if (await IsBookedAsync(vehicleId, task)) throw new InvalidOperationException("This service already has an open work order.");
        return await OpenOrderAsync(vehicleId, TaskComponents[task], task);
    }

    public async Task<bool> IsBookedAsync(string vehicleId, string task) =>
        (await WorkOrdersAsync()).Any(o => o.VehicleId == vehicleId && IsOpen(o) && o.Requests.Any(r => r.Description == task));

    public static bool IsOpen(WorkOrder order) => order.Status is not (WorkOrderStatus.Completed or WorkOrderStatus.Invoiced or WorkOrderStatus.Cancelled);

    // Factory

    public IReadOnlyList<ProductionOrder> ProductionOrders => Locked(() => _factory.Orders.OrderBy(o => o.Id, StringComparer.Ordinal).ToArray());
    public IReadOnlyList<ProductUnit> UnitsAt(int sequence) => Locked(() => _factory.Units.Where(u => _factory.NextStep(u.Serial)?.Sequence == sequence).ToArray());
    public IReadOnlyList<ProductUnit> WhereUsed(string lot) => Locked(() => _factory.WhereUsed(lot));
    public double FirstPassYield => Locked(_factory.FirstPassYield);
    public int Started(string orderId) => Locked(() => _factory.Units.Count(u => u.OrderId == orderId && u.Status != UnitStatus.Scrapped));

    public Task ReleaseProductionAsync(int quantity)
    {
        if (quantity is < 1 or > 500) throw new ArgumentOutOfRangeException(nameof(quantity), "Enter a quantity from 1 to 500.");
        return RecordAsync(new("", default, FactoryAction.Release, $"PO-{Locked(() => _factory.Orders.Count()) + 1:0000}", Number: quantity));
    }

    /// <summary>Starts the next unit of an order and records the cell lot used in it.</summary>
    public async Task<string> StartUnitAsync(string orderId, string cellLot)
    {
        if (string.IsNullOrWhiteSpace(cellLot)) throw new ArgumentException("Enter the cell lot, so that the unit can be traced.");
        string serial = Locked(() => $"{orderId[3..]}-{_factory.Units.Count(u => u.OrderId == orderId) + 1:000}");
        await RecordAsync(new("", default, FactoryAction.Start, orderId, serial, cellLot.Trim()));
        return serial;
    }

    public Task CompleteStepAsync(string serial, int sequence, bool passed, bool scrap, string by) =>
        RecordAsync(new("", default, FactoryAction.Complete, "", serial, Number: sequence, Passed: passed, Scrap: scrap, By: by));

    private Task RecordAsync(FactoryEntry entry) => Change(async () =>
    {
        entry = entry with { Id = (_entries + 1).ToString("D12", System.Globalization.CultureInfo.InvariantCulture), At = _clock.GetUtcNow() };
        // The rules are checked first, so the log only holds changes that can be repeated.
        await ApplyAsync(entry);
        _entries++;
        await _store.Repository<FactoryEntry>().SaveAsync(entry);
        return true;
    });

    private async Task ApplyAsync(FactoryEntry e)
    {
        switch (e.Action)
        {
            case FactoryAction.Release: _factory.Release(new() { Id = e.OrderId, ProductId = BatteryRouting.ProductId, Quantity = e.Number }, BatteryRouting); break;
            case FactoryAction.Start: _factory.StartUnit(e.OrderId, e.Serial); _factory.Consume(e.Serial, "cells", e.Item); break;
            case FactoryAction.Complete:
                await _factory.CompleteStepAsync(e.Serial, e.Number, BatteryRouting.Steps.First(s => s.Sequence == e.Number).Capability, e.By, e.Passed, e.Scrap);
                break;
        }
    }

    private T Locked<T>(Func<T> read)
    {
        _gate.Wait();
        try { return read(); } finally { _gate.Release(); }
    }

    private async Task<T> Change<T>(Func<Task<T>> change)
    {
        T result;
        await _gate.WaitAsync();
        try { result = await change(); } finally { _gate.Release(); }
        Changed?.Invoke();
        return result;
    }

    private static async Task<IReadOnlyList<T>> All<T>(IRepository<T> repository) where T : class, IEntity
    {
        var list = new List<T>();
        await foreach (var item in repository.ListAsync()) list.Add(item);
        return list;
    }

    public void Dispose() { _store.Dispose(); _gate.Dispose(); }

    private sealed class ReplayClock(TimeProvider real) : TimeProvider
    {
        public DateTimeOffset? Fixed { get; set; }
        public override DateTimeOffset GetUtcNow() => Fixed ?? real.GetUtcNow();
    }
}
