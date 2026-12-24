using Automotive.Net.Fleet;
using Automotive.Net.Telematics;
using CesiumNet;
using GeoPoint = Automotive.Net.Telematics.GeoPoint;
using GlobePoint = CesiumNet.GeoPoint;

namespace Automotive.Net.Adapters.Cesium;

/// <summary>Describes fleet data as globe entities. Add them with the controller of the Cesium.Net Blazor or Avalonia control.</summary>
public static class FleetGlobe
{
    /// <summary>A vehicle that moves along its track while the globe clock runs, followed by its path.</summary>
    public static EntityOptions Vehicle(Trip trip, string color = "#0B6871")
    {
        // The globe needs increasing times; a vehicle may send two packets with the same time.
        var track = trip.Track.OrderBy(p => p.Time).DistinctBy(p => p.Time).ToList();
        if (track.Count < 2) throw new ArgumentException("A trip needs at least two positions with different times.", nameof(trip));
        return new()
        {
            Id = $"{trip.VehicleId}-{trip.Start:yyyyMMddHHmmss}", Name = trip.VehicleId,
            SampledPosition = SampledPositions.From(track.Select(p => (p.Time, On(p.Position))), InterpolationKind.Linear, 1),
            Availability = new(track[0].Time, track[^1].Time),
            Point = new() { Color = color, OutlineColor = "#FFFFFF", OutlineWidth = 2 },
            Path = new() { Width = 4, TrailTime = trip.Duration.TotalSeconds, LeadTime = 0, Material = CesiumMaterial.Solid(color) },
        };
    }

    public static EntityOptions Fence(GeoFence fence, string color = "#F2B705") => new()
    {
        Id = fence.Id, Name = fence.Name,
        Polygon = new() { Positions = [.. fence.Vertices.Select(On)], Material = CesiumMaterial.Solid(color + "55"), Outline = true, OutlineColor = color, Height = 0 },
    };

    /// <summary>One line for each route, from the depot past its stops and back.</summary>
    public static IReadOnlyList<EntityOptions> Routes(GeoPoint depot, RoutePlan plan)
    {
        string[] colors = ["#008D98", "#D97F00", "#5B4BB7", "#C2406B"];
        return [.. plan.Routes.Select((r, i) => new EntityOptions
        {
            Id = $"route-{i + 1}", Name = $"Route {i + 1}",
            Description = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{r.Stops.Count} stops, {r.DistanceKm:0.0} km, {r.LoadKg:0} kg"),
            Polyline = new() { Positions = [On(depot), .. r.Stops.Select(s => On(s.Position)), On(depot)], Width = 4, Material = CesiumMaterial.Solid(colors[i % colors.Length]) },
        })];
    }

    private static GlobePoint On(GeoPoint p) => new(p.Longitude, p.Latitude);
}
