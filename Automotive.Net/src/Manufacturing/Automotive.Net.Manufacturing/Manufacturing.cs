using Automotive.Net.Core;

namespace Automotive.Net.Manufacturing;

/// <summary>A machine, cell or manual station.</summary>
public sealed record Workstation(string Id, string Name, string Capability) : IEntity;

/// <summary>One step of a routing.</summary>
/// <param name="Capability">Kind of workstation that can perform the step.</param>
public sealed record RoutingStep(int Sequence, string Name, string Capability, double MinutesPerUnit, double SetupMinutes = 0);

/// <summary>The ordered steps to make a product.</summary>
public sealed record Routing(string ProductId, IReadOnlyList<RoutingStep> Steps);

public enum ProductionOrderStatus { Planned, Released, InProgress, Completed, Cancelled }

public sealed record ProductionOrder : IEntity
{
    public required string Id { get; init; }
    public required string ProductId { get; init; }
    public required int Quantity { get; init; }
    /// <summary>Due time in minutes from the start of the planning horizon.</summary>
    public double DueMinutes { get; init; } = double.PositiveInfinity;
    public int Priority { get; init; } = 1;
    public ProductionOrderStatus Status { get; init; } = ProductionOrderStatus.Planned;
    public int Good { get; init; }
    public int Scrap { get; init; }
}

/// <summary>Overall Equipment Effectiveness (ISO 22400).</summary>
public sealed record Oee(double Availability, double Performance, double Quality)
{
    public double Value => Availability * Performance * Quality;

    public static Oee Calculate(double plannedMinutes, double downtimeMinutes, double idealCycleSeconds, int total, int good)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(plannedMinutes);
        if (downtimeMinutes < 0 || downtimeMinutes > plannedMinutes) throw new ArgumentOutOfRangeException(nameof(downtimeMinutes));
        if (good < 0 || good > total) throw new ArgumentOutOfRangeException(nameof(good));
        double run = plannedMinutes - downtimeMinutes;
        return new(run / plannedMinutes, run > 0 ? idealCycleSeconds * total / 60 / run : 0, total > 0 ? (double)good / total : 0);
    }
}

/// <summary>A task of an assembly line with its predecessors.</summary>
public sealed record AssemblyTask(string Id, string Name, double Seconds, params string[] Predecessors);

public sealed record LineStation(int Number, IReadOnlyList<AssemblyTask> Tasks, double Seconds);

public sealed record LineBalance(IReadOnlyList<LineStation> Stations, double TaktSeconds)
{
    public double Efficiency => Stations.Sum(s => s.Seconds) / (Stations.Count * TaktSeconds);
    public double BottleneckSeconds => Stations.Max(s => s.Seconds);
}

/// <summary>Ranked positional weight line balancing.</summary>
public static class LineBalancer
{
    public static double Takt(double availableMinutes, int demand) => availableMinutes * 60 / demand;

    public static LineBalance Balance(IReadOnlyList<AssemblyTask> tasks, double taktSeconds)
    {
        var byId = tasks.ToDictionary(t => t.Id);
        foreach (var t in tasks)
        {
            if (t.Seconds > taktSeconds) throw new ArgumentException($"Task {t.Id} takes {t.Seconds} s, longer than the takt time of {taktSeconds} s.");
            foreach (var p in t.Predecessors) if (!byId.ContainsKey(p)) throw new ArgumentException($"Task {t.Id} refers to unknown predecessor {p}.");
        }
        var followers = tasks.ToDictionary(t => t.Id, _ => new HashSet<string>());
        var visiting = new HashSet<string>();
        var order = new List<string>();
        foreach (var t in tasks) Visit(t.Id);
        // Reverse topological order lets each task collect everything downstream of it.
        for (int i = order.Count - 1; i >= 0; i--)
            foreach (var p in byId[order[i]].Predecessors) { followers[p].Add(order[i]); followers[p].UnionWith(followers[order[i]]); }

        var remaining = tasks.OrderByDescending(t => t.Seconds + followers[t.Id].Sum(f => byId[f].Seconds)).ThenBy(t => t.Id, StringComparer.Ordinal).ToList();
        var done = new HashSet<string>();
        var stations = new List<LineStation>();
        while (remaining.Count > 0)
        {
            var station = new List<AssemblyTask>();
            double load = 0;
            while (remaining.FirstOrDefault(t => load + t.Seconds <= taktSeconds + 1e-9 && t.Predecessors.All(done.Contains)) is { } next)
            {
                station.Add(next);
                load += next.Seconds;
                done.Add(next.Id);
                remaining.Remove(next);
            }
            stations.Add(new(stations.Count + 1, station, load));
        }
        return new(stations, taktSeconds);

        void Visit(string id)
        {
            if (order.Contains(id)) return;
            if (!visiting.Add(id)) throw new ArgumentException($"The precedence graph has a cycle at task {id}.");
            foreach (var p in byId[id].Predecessors) Visit(p);
            visiting.Remove(id);
            order.Add(id);
        }
    }
}

/// <summary>An operation placed on a workstation. Times are minutes from the start of the horizon.</summary>
public sealed record ScheduledOperation(string OrderId, string ProductId, RoutingStep Step, string WorkstationId, double Start, double End);

public sealed record Schedule(IReadOnlyList<ScheduledOperation> Operations, double Makespan, double TotalTardiness)
{
    public double Utilization(string workstationId) => Makespan <= 0 ? 0 : Operations.Where(o => o.WorkstationId == workstationId).Sum(o => o.End - o.Start) / Makespan;
}

/// <summary>Flexible job-shop scheduling: a list scheduler improved by local search over order priorities.</summary>
public sealed class ProductionScheduler(IReadOnlyList<Workstation> workstations, IReadOnlyDictionary<string, Routing> routings)
{
    /// <param name="iterations">Local search steps. The result is deterministic for a given seed.</param>
    public Schedule Plan(IReadOnlyList<ProductionOrder> orders, int iterations = 400, int seed = 1)
    {
        foreach (var o in orders)
        {
            if (!routings.TryGetValue(o.ProductId, out var routing)) throw new KeyNotFoundException($"No routing for product '{o.ProductId}'.");
            foreach (var s in routing.Steps)
                if (workstations.All(w => w.Capability != s.Capability)) throw new InvalidOperationException($"No workstation can perform '{s.Capability}'.");
        }
        // Operation-based encoding: the n-th appearance of an order is its n-th step.
        var sequence = orders.OrderByDescending(o => o.Priority).ThenBy(o => o.DueMinutes).ThenBy(o => o.Id, StringComparer.Ordinal)
            .SelectMany(o => Enumerable.Repeat(o, routings[o.ProductId].Steps.Count)).ToArray();
        var best = Build(sequence);
        var random = new Random(seed);
        for (int i = 0; i < iterations && sequence.Length > 1; i++)
        {
            int a = random.Next(sequence.Length), b = random.Next(sequence.Length);
            if (sequence[a].Id == sequence[b].Id) continue;
            (sequence[a], sequence[b]) = (sequence[b], sequence[a]);
            var candidate = Build(sequence);
            if (Cost(candidate) <= Cost(best)) best = candidate;
            else (sequence[a], sequence[b]) = (sequence[b], sequence[a]);
        }
        return best;
    }

    private static double Cost(Schedule s) => s.Makespan + 5 * s.TotalTardiness;

    private Schedule Build(IReadOnlyList<ProductionOrder> sequence)
    {
        var free = workstations.ToDictionary(w => w.Id, _ => 0.0);
        var lastProduct = new Dictionary<string, string>();
        var progress = new Dictionary<string, (int Step, double Ready)>();
        var operations = new List<ScheduledOperation>(sequence.Count);
        double tardiness = 0;
        foreach (var order in sequence)
        {
            var (index, ready) = progress.GetValueOrDefault(order.Id);
            var steps = routings[order.ProductId].Steps;
            var step = steps[index];
            (string Id, double Start, double End)? chosen = null;
            foreach (var w in workstations)
            {
                if (w.Capability != step.Capability) continue;
                double start = Math.Max(free[w.Id], ready);
                double setup = lastProduct.GetValueOrDefault(w.Id) == order.ProductId ? 0 : step.SetupMinutes;
                double end = start + setup + step.MinutesPerUnit * order.Quantity;
                if (chosen is null || end < chosen.Value.End) chosen = (w.Id, start, end);
            }
            var c = chosen!.Value;
            free[c.Id] = c.End;
            lastProduct[c.Id] = order.ProductId;
            progress[order.Id] = (index + 1, c.End);
            operations.Add(new(order.Id, order.ProductId, step, c.Id, c.Start, c.End));
            if (index == steps.Count - 1 && c.End > order.DueMinutes) tardiness += (c.End - order.DueMinutes) * order.Priority;
        }
        return new(operations, operations.Count == 0 ? 0 : operations.Max(o => o.End), tardiness);
    }
}

/// <summary>Reliability figures from a machine's failure log.</summary>
public sealed record EquipmentReliability(double MtbfHours, double MttrHours)
{
    public double Availability => MtbfHours / (MtbfHours + MttrHours);

    /// <summary>Hours between preventive services so that the failure probability stays below a limit (constant failure rate).</summary>
    public double PreventiveInterval(double maxFailureProbability = 0.1) => -MtbfHours * Math.Log(1 - maxFailureProbability);

    public static EquipmentReliability FromLog(double operatingHours, IReadOnlyCollection<double> repairHours)
    {
        if (repairHours.Count == 0) throw new ArgumentException("At least one failure is needed to estimate reliability.", nameof(repairHours));
        return new(operatingHours / repairHours.Count, repairHours.Average());
    }
}
