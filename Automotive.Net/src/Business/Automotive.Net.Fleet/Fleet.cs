using Automotive.Net.Core;
using Automotive.Net.Core.Events;
using Automotive.Net.Telematics;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Fleet;

/// <summary>A periodic service. It is due at whichever limit comes first.</summary>
public sealed record MaintenanceTask(string Name, double EveryKm, int EveryMonths, Money EstimatedCost);

/// <summary>When a task was last done on a vehicle.</summary>
public sealed record MaintenanceState(string VehicleId, string Task, double LastKm, DateOnly LastDate);

public sealed record MaintenanceForecast(string VehicleId, string Task, double DueAtKm, DateOnly DueDate, int DaysLeft, Money Cost)
{
    public bool IsOverdue => DaysLeft < 0;
}

/// <summary>Predicts service dates from odometer and usage.</summary>
public static class MaintenancePlanner
{
    public static IReadOnlyList<MaintenanceTask> StandardTasks { get; } =
        [new("Engine oil and filter", 10_000, 6, Money.Idr(850_000)), new("Brake inspection", 20_000, 12, Money.Idr(400_000)), new("Tyre rotation", 10_000, 12, Money.Idr(250_000)), new("Coolant change", 40_000, 24, Money.Idr(650_000))];

    public static IReadOnlyList<MaintenanceForecast> Plan(VehicleInstance vehicle, double kmPerDay, IReadOnlyList<MaintenanceTask> tasks, IReadOnlyList<MaintenanceState> states, DateOnly today)
    {
        var result = new List<MaintenanceForecast>();
        foreach (var task in tasks)
        {
            var state = states.FirstOrDefault(s => s.VehicleId == vehicle.Id && s.Task == task.Name) ?? new(vehicle.Id, task.Name, 0, vehicle.BuiltOn);
            double dueKm = state.LastKm + task.EveryKm;
            var byDate = state.LastDate.AddMonths(task.EveryMonths);
            double days = kmPerDay > 0 ? (dueKm - vehicle.OdometerKm) / kmPerDay : 36_500;
            var byDistance = today.AddDays((int)Math.Clamp(Math.Floor(days), -36_500, 36_500));
            var due = byDistance < byDate ? byDistance : byDate;
            result.Add(new(vehicle.Id, task.Name, dueKm, due, due.DayNumber - today.DayNumber, task.EstimatedCost));
        }
        return [.. result.OrderBy(r => r.DueDate)];
    }

    /// <summary>Publishes an event for everything due within a number of days.</summary>
    public static async Task<int> NotifyAsync(IEnumerable<MaintenanceForecast> plan, IEventBus events, int withinDays = 14, CancellationToken cancellationToken = default)
    {
        int count = 0;
        foreach (var f in plan.Where(f => f.DaysLeft <= withinDays))
        {
            await events.PublishAsync(new MaintenanceDue(f.VehicleId, f.Task, f.DueAtKm, f.DueDate), cancellationToken).ConfigureAwait(false);
            count++;
        }
        return count;
    }
}

public sealed record VehicleCost(string VehicleId, double DistanceKm, Money Energy, Money Maintenance, Money Fixed)
{
    public Money Total => Energy + Maintenance + Fixed;
    public Money PerKm => DistanceKm > 0 ? new(Math.Round(Total.Amount / (decimal)DistanceKm, 2), Total.Currency) : Money.Zero(Total.Currency);
}

public sealed record Utilization(string VehicleId, int Trips, double DistanceKm, double DrivingHours, double Share);

public static class FleetAnalytics
{
    /// <summary>Driving time as a share of the available hours in a period.</summary>
    public static IReadOnlyList<Utilization> Utilization(IEnumerable<Trip> trips, IEnumerable<string> vehicleIds, double availableHours)
    {
        var byVehicle = trips.ToLookup(t => t.VehicleId);
        return [.. vehicleIds.Select(id => new Utilization(id, byVehicle[id].Count(), byVehicle[id].Sum(t => t.DistanceKm), byVehicle[id].Sum(t => t.Duration.TotalHours), byVehicle[id].Sum(t => t.Duration.TotalHours) / availableHours))
            .OrderByDescending(u => u.Share)];
    }
}

/// <summary>A delivery or visit.</summary>
public sealed record Stop(string Id, GeoPoint Position, double DemandKg);

public sealed record VehicleRoute(IReadOnlyList<Stop> Stops, double DistanceKm, double LoadKg);

public sealed record RoutePlan(IReadOnlyList<VehicleRoute> Routes)
{
    public double TotalKm => Routes.Sum(r => r.DistanceKm);
}

/// <summary>Capacitated vehicle routing: Clarke–Wright savings followed by 2-opt on every route.</summary>
public static class RoutePlanner
{
    /// <param name="detour">Ratio of road distance to straight-line distance.</param>
    public static RoutePlan Plan(GeoPoint depot, IReadOnlyList<Stop> stops, double capacityKg, double detour = 1.3)
    {
        if (stops.FirstOrDefault(s => s.DemandKg > capacityKg) is { } big) throw new ArgumentException($"Stop {big.Id} needs {big.DemandKg} kg, more than the vehicle capacity of {capacityKg} kg.");
        var routes = stops.ToDictionary(s => s, s => new List<Stop> { s });
        var savings = new List<(double Saving, Stop A, Stop B)>();
        for (int i = 0; i < stops.Count; i++)
            for (int j = i + 1; j < stops.Count; j++)
                savings.Add((depot.DistanceKm(stops[i].Position) + depot.DistanceKm(stops[j].Position) - stops[i].Position.DistanceKm(stops[j].Position), stops[i], stops[j]));
        foreach (var (saving, a, b) in savings.OrderByDescending(s => s.Saving))
        {
            var (ra, rb) = (routes[a], routes[b]);
            if (saving <= 0 || ra == rb || ra.Sum(s => s.DemandKg) + rb.Sum(s => s.DemandKg) > capacityKg) continue;
            // Only route ends can be joined; reverse a route when needed.
            if (ra[^1] != a) { if (ra[0] != a) continue; ra.Reverse(); }
            if (rb[0] != b) { if (rb[^1] != b) continue; rb.Reverse(); }
            ra.AddRange(rb);
            foreach (var s in rb) routes[s] = ra;
        }
        return new([.. routes.Values.Distinct().Select(r =>
        {
            Improve(depot, r);
            return new VehicleRoute(r, Length(depot, r) * detour, r.Sum(s => s.DemandKg));
        }).OrderByDescending(r => r.DistanceKm)]);
    }

    private static double Length(GeoPoint depot, List<Stop> route)
    {
        double km = depot.DistanceKm(route[0].Position) + route[^1].Position.DistanceKm(depot);
        for (int i = 1; i < route.Count; i++) km += route[i - 1].Position.DistanceKm(route[i].Position);
        return km;
    }

    private static void Improve(GeoPoint depot, List<Stop> r)
    {
        GeoPoint At(int i) => i < 0 || i >= r.Count ? depot : r[i].Position;
        for (bool better = true; better;)
        {
            better = false;
            for (int i = 0; i < r.Count - 1; i++)
                for (int j = i + 1; j < r.Count; j++)
                {
                    double now = At(i - 1).DistanceKm(At(i)) + At(j).DistanceKm(At(j + 1)), then = At(i - 1).DistanceKm(At(j)) + At(i).DistanceKm(At(j + 1));
                    if (then >= now - 1e-9) continue;
                    r.Reverse(i, j - i + 1);
                    better = true;
                }
        }
    }
}
