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
    public static RoutePlan Plan(GeoPoint depot, IReadOnlyList<Stop> stops, double capacityKg, double detour = 1.3) =>
        Plan(depot, stops, capacityKg, (a, b) => a.DistanceKm(b) * detour);

    /// <summary>Plans with any distance, for example from a road network. It may differ by direction, as with one-way streets.</summary>
    /// <exception cref="ArgumentException">A stop is too heavy or cannot be reached.</exception>
    public static RoutePlan Plan(GeoPoint depot, IReadOnlyList<Stop> stops, double capacityKg, Func<GeoPoint, GeoPoint, double> distanceKm)
    {
        ArgumentNullException.ThrowIfNull(distanceKm);
        // Road distances are expensive, so ask for each pair once.
        var known = new Dictionary<(GeoPoint, GeoPoint), double>();
        double Km(GeoPoint a, GeoPoint b)
        {
            if (a == b) return 0;
            if (known.TryGetValue((a, b), out double km)) return km;
            return known[(a, b)] = distanceKm(a, b);
        }
        if (stops.FirstOrDefault(s => !double.IsFinite(Km(depot, s.Position)) || !double.IsFinite(Km(s.Position, depot))) is { } lost) throw new ArgumentException($"Stop {lost.Id} has no route from the depot and back.");
        if (stops.FirstOrDefault(s => s.DemandKg > capacityKg) is { } big) throw new ArgumentException($"Stop {big.Id} needs {big.DemandKg} kg, more than the vehicle capacity of {capacityKg} kg.");
        var routes = stops.ToDictionary(s => s, s => new List<Stop> { s });
        var savings = new List<(double Saving, Stop A, Stop B)>();
        foreach (var a in stops)
            foreach (var b in stops)
                if (a != b) savings.Add((Km(a.Position, depot) + Km(depot, b.Position) - Km(a.Position, b.Position), a, b));
        foreach (var (saving, a, b) in savings.OrderByDescending(s => s.Saving).ThenBy(s => Km(s.A.Position, s.B.Position)))
        {
            var (ra, rb) = (routes[a], routes[b]);
            if (saving <= 0 || ra == rb || ra.Sum(s => s.DemandKg) + rb.Sum(s => s.DemandKg) > capacityKg) continue;
            // Only route ends can be joined; reverse a route when needed.
            bool turnA = ra[^1] != a, turnB = rb[0] != b;
            if ((turnA && ra[0] != a) || (turnB && rb[^1] != b)) continue;
            List<Stop> joined = [.. turnA ? Enumerable.Reverse(ra) : ra, .. turnB ? Enumerable.Reverse(rb) : rb];
            // A reversed route can be longer or impossible with one-way streets.
            if ((turnA || turnB) && Length(depot, joined, Km) >= Length(depot, ra, Km) + Length(depot, rb, Km)) continue;
            foreach (var s in joined) routes[s] = joined;
        }
        return new([.. routes.Values.Distinct().Select(r =>
        {
            Improve(depot, r, Km);
            return new VehicleRoute(r, Length(depot, r, Km), r.Sum(s => s.DemandKg));
        }).OrderByDescending(r => r.DistanceKm)]);
    }

    private static double Length(GeoPoint depot, List<Stop> route, Func<GeoPoint, GeoPoint, double> km)
    {
        double total = km(depot, route[0].Position) + km(route[^1].Position, depot);
        for (int i = 1; i < route.Count; i++) total += km(route[i - 1].Position, route[i].Position);
        return total;
    }

    private static void Improve(GeoPoint depot, List<Stop> r, Func<GeoPoint, GeoPoint, double> km)
    {
        GeoPoint At(int i) => i < 0 || i >= r.Count ? depot : r[i].Position;
        for (bool better = true; better;)
        {
            better = false;
            for (int i = 0; i < r.Count - 1; i++)
            {
                double forward = 0, backward = 0; // length of i..j in both directions
                for (int j = i + 1; j < r.Count; j++)
                {
                    forward += km(At(j - 1), At(j)); backward += km(At(j), At(j - 1));
                    double now = km(At(i - 1), At(i)) + forward + km(At(j), At(j + 1)), then = km(At(i - 1), At(j)) + backward + km(At(i), At(j + 1));
                    if (then >= now - 1e-9) continue;
                    r.Reverse(i, j - i + 1);
                    (forward, backward) = (backward, forward);
                    better = true;
                }
            }
        }
    }
}
