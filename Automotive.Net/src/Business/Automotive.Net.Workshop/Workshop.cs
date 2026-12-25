using System.Text;
using Automotive.Net.Core;
using Automotive.Net.Core.Events;
using Automotive.Net.Parts;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Workshop;

public sealed record Customer(string Id, string Name, string Phone, string? Email = null) : IEntity;

public sealed record Technician(string Id, string Name, IReadOnlyList<string> Skills) : IEntity;

/// <summary>A problem to work on. Created from a complaint or from a diagnostic recommendation.</summary>
/// <param name="ComponentId">Used to look up labour time and parts.</param>
/// <param name="TroubleCodes">Codes that led to the job, if any.</param>
public sealed record WorkRequest(string ComponentId, string Description, IReadOnlyList<string> TroubleCodes);

public sealed record LaborLine(string Description, double Hours, Money RatePerHour)
{
    public Money Total => (RatePerHour * (decimal)Hours).Rounded();
}

public sealed record PartLine(string PartNumber, string Name, int Quantity, Money UnitPrice, bool Reserved)
{
    public Money Total => UnitPrice * Quantity;
}

public enum WorkOrderStatus { Draft, AwaitingApproval, Approved, InProgress, QualityCheck, Completed, Invoiced, Cancelled }

public sealed record StatusChange(WorkOrderStatus Status, DateTimeOffset At, string By);

public sealed record WorkOrder : IEntity
{
    public required string Id { get; init; }
    public required string VehicleId { get; init; }
    public required string CustomerId { get; init; }
    public string? DiagnosticSessionId { get; init; }
    public string? TechnicianId { get; init; }
    public double OdometerKm { get; init; }
    public WorkOrderStatus Status { get; init; }
    public IReadOnlyList<WorkRequest> Requests { get; init; } = [];
    public IReadOnlyList<LaborLine> Labor { get; init; } = [];
    public IReadOnlyList<PartLine> Parts { get; init; } = [];
    public IReadOnlyList<StatusChange> History { get; init; } = [];
    public decimal TaxRate { get; init; } = 0.11m;
    public string Currency { get; init; } = "IDR";
    public string? Notes { get; init; }

    public Money Subtotal => Labor.Select(l => l.Total).Concat(Parts.Select(p => p.Total)).Aggregate(Money.Zero(Currency), (a, b) => a + b);
    public Money Tax => (Subtotal * TaxRate).Rounded();
    public Money Total => Subtotal + Tax;
    public bool WaitingForParts => Parts.Any(p => !p.Reserved);
}

/// <summary>A completed service, kept for the life of the vehicle.</summary>
public sealed record ServiceRecord(string Id, string VehicleId, DateOnly Date, double OdometerKm, string WorkOrderId, IReadOnlyList<string> Work, IReadOnlyList<string> PartNumbers, Money Total) : IEntity;

/// <summary>Standard labour times per component.</summary>
public sealed class LaborCatalog(IReadOnlyDictionary<string, (string Operation, double Hours)> times, Money ratePerHour)
{
    public static LaborCatalog Default { get; } = new(new Dictionary<string, (string, double)>
    {
        ["ignition"] = ("Diagnose misfire, replace coil and spark plugs", 1.2), ["cooling"] = ("Pressure-test cooling system, replace thermostat", 1.8),
        ["charging"] = ("Test charging system, replace alternator", 1.6), ["intake"] = ("Smoke-test intake, replace gaskets", 2.0),
        ["catalyst"] = ("Replace catalytic converter", 2.2), ["wheel-speed-sensor"] = ("Replace wheel speed sensor", 0.8),
        ["oil-filter"] = ("Engine oil and filter service", 0.6), ["brake-pads"] = ("Replace front brake pads", 1.0),
    }, Money.Idr(275_000));

    public Money RatePerHour { get; } = ratePerHour;

    /// <summary>Unlisted components get one hour of diagnosis.</summary>
    public LaborLine For(string componentId) => times.TryGetValue(componentId, out var t) ? new(t.Operation, t.Hours, RatePerHour) : new($"Diagnose {componentId}", 1.0, RatePerHour);
}

/// <summary>Creates and moves work orders through the workshop.</summary>
public sealed class WorkshopService(PartsCatalog catalog, PartsInventory inventory, IRepository<WorkOrder> orders, IRepository<ServiceRecord> history,
    LaborCatalog? labor = null, IEventBus? events = null, TimeProvider? clock = null)
{
    private static readonly Dictionary<WorkOrderStatus, WorkOrderStatus[]> Transitions = new()
    {
        [WorkOrderStatus.Draft] = [WorkOrderStatus.AwaitingApproval, WorkOrderStatus.Cancelled],
        [WorkOrderStatus.AwaitingApproval] = [WorkOrderStatus.Approved, WorkOrderStatus.Draft, WorkOrderStatus.Cancelled],
        [WorkOrderStatus.Approved] = [WorkOrderStatus.InProgress, WorkOrderStatus.Cancelled],
        [WorkOrderStatus.InProgress] = [WorkOrderStatus.QualityCheck],
        [WorkOrderStatus.QualityCheck] = [WorkOrderStatus.Completed, WorkOrderStatus.InProgress],
        [WorkOrderStatus.Completed] = [WorkOrderStatus.Invoiced],
        [WorkOrderStatus.Invoiced] = [], [WorkOrderStatus.Cancelled] = [],
    };

    /// <summary>Statuses an order can move to from <paramref name="status"/>.</summary>
    public static IReadOnlyList<WorkOrderStatus> NextStatuses(WorkOrderStatus status) => Transitions[status];

    private readonly LaborCatalog _labor = labor ?? LaborCatalog.Default;
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <summary>Opens a draft order with labour, fitting parts and stock reservations for each request.</summary>
    /// <param name="preferAftermarket">Uses the cheapest fitting part instead of the OEM part.</param>
    public async Task<WorkOrder> OpenAsync(VehicleInstance vehicle, VehicleDefinition definition, string customerId, IEnumerable<WorkRequest> requests,
        string? diagnosticSessionId = null, bool preferAftermarket = false, CancellationToken cancellationToken = default)
    {
        string id = $"WO-{Guid.CreateVersion7():N}";
        var list = requests.ToArray();
        if (list.Length == 0) throw new ArgumentException("A work order needs at least one request.", nameof(requests));
        var parts = new List<PartLine>();
        foreach (var component in list.Select(r => r.ComponentId).Distinct())
        {
            var candidates = catalog.Find(definition, component);
            var part = preferAftermarket ? candidates.MinBy(p => p.Price.Amount) : candidates.FirstOrDefault();
            if (part is not null) parts.Add(new(part.PartNumber, part.Name, 1, part.Price, inventory.TryReserve(part.PartNumber, 1, id)));
        }
        var order = new WorkOrder
        {
            Id = id, VehicleId = vehicle.Id, CustomerId = customerId, DiagnosticSessionId = diagnosticSessionId, OdometerKm = vehicle.OdometerKm, Requests = list,
            Labor = [.. list.Select(r => r.ComponentId).Distinct().Select(_labor.For)], Parts = parts,
            History = [new(WorkOrderStatus.Draft, _clock.GetUtcNow(), "system")],
        };
        await orders.SaveAsync(order, cancellationToken).ConfigureAwait(false);
        return order;
    }

    /// <summary>Moves an order to its next status. Parts are issued when work starts; history is written on completion.</summary>
    public async Task<WorkOrder> MoveAsync(string orderId, WorkOrderStatus target, string by, CancellationToken cancellationToken = default)
    {
        var order = await orders.FindAsync(orderId, cancellationToken).ConfigureAwait(false) ?? throw new KeyNotFoundException($"Unknown work order '{orderId}'.");
        if (!Transitions[order.Status].Contains(target)) throw new InvalidOperationException($"A work order cannot go from {order.Status} to {target}.");

        // Rework after a failed quality check must not issue the same parts twice.
        if (target == WorkOrderStatus.InProgress && order.Status == WorkOrderStatus.Approved)
        {
            var lines = order.Parts.Select(p => p.Reserved ? p : p with { Reserved = inventory.TryReserve(p.PartNumber, p.Quantity, order.Id) }).ToArray();
            order = order with { Parts = lines };
            if (order.WaitingForParts)
            {
                await orders.SaveAsync(order, cancellationToken).ConfigureAwait(false);
                throw new InvalidOperationException($"Waiting for parts: {string.Join(", ", lines.Where(p => !p.Reserved).Select(p => p.PartNumber))}.");
            }
            foreach (var p in lines) await inventory.ConsumeAsync(p.PartNumber, p.Quantity, order.Id, cancellationToken).ConfigureAwait(false);
        }
        if (target == WorkOrderStatus.Cancelled) inventory.ReleaseReservations(order.Id);

        order = order with { Status = target, History = [.. order.History, new(target, _clock.GetUtcNow(), by)] };
        await orders.SaveAsync(order, cancellationToken).ConfigureAwait(false);
        if (target == WorkOrderStatus.Completed)
        {
            await history.SaveAsync(new($"SR-{order.Id[3..]}", order.VehicleId, DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime), order.OdometerKm, order.Id,
                [.. order.Labor.Select(l => l.Description)], [.. order.Parts.Select(p => p.PartNumber)], order.Total), cancellationToken).ConfigureAwait(false);
            if (events is not null) await events.PublishAsync(new WorkOrderCompleted(order.Id, order.VehicleId, order.Total), cancellationToken).ConfigureAwait(false);
        }
        return order;
    }

    public async Task<IReadOnlyList<ServiceRecord>> HistoryAsync(string vehicleId, CancellationToken cancellationToken = default)
    {
        var result = new List<ServiceRecord>();
        await foreach (var r in history.ListAsync(cancellationToken).ConfigureAwait(false)) if (r.VehicleId == vehicleId) result.Add(r);
        return [.. result.OrderByDescending(r => r.Date).ThenByDescending(r => r.OdometerKm)];
    }
}

/// <summary>A reserved time in the workshop.</summary>
public sealed record Booking(string Id, string VehicleId, string TechnicianId, DateTime Start, TimeSpan Duration, string Reason) : IEntity
{
    public DateTime End => Start + Duration;
}

/// <summary>Finds free technician time inside opening hours.</summary>
public sealed class BookingCalendar(IReadOnlyList<Technician> technicians, TimeOnly opens, TimeOnly closes)
{
    private readonly List<Booking> _bookings = [];

    public IReadOnlyList<Booking> Bookings => _bookings;

    /// <summary>Books the earliest slot of a technician who has the skill. Sundays are closed.</summary>
    public Booking Book(string vehicleId, string skill, TimeSpan duration, DateTime notBefore, string reason)
    {
        if (duration <= TimeSpan.Zero || duration > closes - opens) throw new ArgumentOutOfRangeException(nameof(duration), "The job must fit in one working day.");
        var skilled = technicians.Where(t => t.Skills.Contains(skill)).ToArray();
        if (skilled.Length == 0) throw new InvalidOperationException($"No technician has the skill '{skill}'.");
        for (var day = DateOnly.FromDateTime(notBefore); ; day = day.AddDays(1))
        {
            if (day.DayOfWeek == DayOfWeek.Sunday) continue;
            var best = skilled.Select(t => (t, Start: FirstGap(t.Id, day))).Where(x => x.Start is not null).OrderBy(x => x.Start).FirstOrDefault();
            if (best.Start is not { } start) continue;
            var booking = new Booking($"BK-{Guid.CreateVersion7():N}", vehicleId, best.t.Id, start, duration, reason);
            _bookings.Add(booking);
            return booking;
        }

        DateTime? FirstGap(string technician, DateOnly day)
        {
            var start = day.ToDateTime(opens);
            if (start < notBefore) start = notBefore;
            foreach (var b in _bookings.Where(b => b.TechnicianId == technician && DateOnly.FromDateTime(b.Start) == day).OrderBy(b => b.Start))
            {
                if (start + duration <= b.Start) break;
                if (b.End > start) start = b.End;
            }
            return start + duration <= day.ToDateTime(closes) ? start : null;
        }
    }
}

/// <summary>Warranty terms, for example three years or 100,000 km.</summary>
public sealed record WarrantyPolicy(int Months, double MaxKm, IReadOnlyList<string> ExcludedComponents)
{
    public static WarrantyPolicy Standard { get; } = new(36, 100_000, ["brake-pads", "oil-filter"]);

    public (bool Covered, string Reason) Check(VehicleInstance vehicle, string componentId, DateOnly date)
    {
        if (ExcludedComponents.Contains(componentId)) return (false, "Wear parts are excluded.");
        if (date > vehicle.BuiltOn.AddMonths(Months)) return (false, $"The {Months}-month period has ended.");
        return vehicle.OdometerKm > MaxKm ? (false, $"The {MaxKm:N0} km limit is exceeded.") : (true, "Covered.");
    }
}

/// <summary>Customer-facing service report.</summary>
public static class ServiceReport
{
    public static string ToMarkdown(WorkOrder o, VehicleInstance vehicle, VehicleDefinition definition, string language = "en")
    {
        string T(string en, string id) => language == "id" ? id : en;
        var b = new StringBuilder();
        b.Append($"# {T("Service report", "Laporan servis")} {o.Id}\n\n**{definition.DisplayName}** · VIN {vehicle.Vin} · {o.OdometerKm:N0} km · {T("status", "status")}: {Status(o.Status, T)}\n\n");
        b.Append($"## {T("Requests", "Permintaan")}\n\n");
        foreach (var r in o.Requests) b.Append($"- {r.Description}{(r.TroubleCodes.Count > 0 ? $" ({string.Join(", ", r.TroubleCodes)})" : "")}\n");
        b.Append($"\n## {T("Work and parts", "Pekerjaan dan suku cadang")}\n\n| {T("Item", "Item")} | {T("Quantity", "Jumlah")} | Total |\n|---|---:|---:|\n");
        foreach (var l in o.Labor) b.Append($"| {l.Description} | {l.Hours:0.0} {T("h", "jam")} | {l.Total} |\n");
        foreach (var p in o.Parts) b.Append($"| {p.Name} ({p.PartNumber}) | {p.Quantity} | {p.Total} |\n");
        b.Append($"| {T("Tax", "Pajak")} {o.TaxRate:P0} | | {o.Tax} |\n| **Total** | | **{o.Total}** |\n\n_{(language == "id" ? AutomotiveNet.CreditsId : AutomotiveNet.Credits)}_\n");
        return b.ToString();
    }

    private static string Status(WorkOrderStatus status, Func<string, string, string> t) => status switch
    {
        WorkOrderStatus.Draft => t("draft", "konsep"), WorkOrderStatus.AwaitingApproval => t("awaiting approval", "menunggu persetujuan"), WorkOrderStatus.Approved => t("approved", "disetujui"),
        WorkOrderStatus.InProgress => t("in progress", "dikerjakan"), WorkOrderStatus.QualityCheck => t("quality check", "pemeriksaan mutu"), WorkOrderStatus.Completed => t("completed", "selesai"),
        WorkOrderStatus.Invoiced => t("invoiced", "ditagih"), WorkOrderStatus.Cancelled => t("cancelled", "dibatalkan"), _ => status.ToString(),
    };
}
