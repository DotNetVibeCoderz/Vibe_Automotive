using Automotive.Net.Adapters.CAD;
using Automotive.Net.Adapters.Cesium;
using Automotive.Net.Adapters.GDAL;
using Automotive.Net.Adapters.GeoPandas;
using Automotive.Net.Adapters.HFNet;
using Automotive.Net.Adapters.MediaPipe;
using Automotive.Net.Adapters.Plotly;
using Automotive.Net.AI;
using Automotive.Net.Fleet;
using Automotive.Net.Simulation;
using Automotive.Net.Telematics;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;
using GDAL.Net;
using GDAL.Net.Processing;
using GDAL.Net.Srs;

namespace Automotive.Net.Adapters.Tests;

public class GeoTests
{
    private static string Temp(string name) => Path.Combine(Directory.CreateTempSubdirectory("automotive").FullName, name);

    [Fact]
    public void Road_network_distance_follows_the_roads()
    {
        // An L-shaped road: 0.01 degrees east, then 0.01 degrees north, and a separate road far away.
        string file = Temp("roads.geojson");
        File.WriteAllText(file, """
            {"type":"FeatureCollection","features":[
            {"type":"Feature","properties":{},"geometry":{"type":"LineString","coordinates":[[106.80,-6.20],[106.81,-6.20]]}},
            {"type":"Feature","properties":{},"geometry":{"type":"LineString","coordinates":[[106.81,-6.20],[106.81,-6.19]]}},
            {"type":"Feature","properties":{},"geometry":{"type":"LineString","coordinates":[[106.90,-6.10],[106.91,-6.10]]}}]}
            """);
        var roads = RoadNetwork.Load(file);
        GeoPoint a = new(-6.20, 106.80), corner = new(-6.20, 106.81), b = new(-6.19, 106.81), island = new(-6.10, 106.90);
        Assert.Equal(a.DistanceKm(corner) + corner.DistanceKm(b), roads.DistanceKm(a, b), 0.01);
        Assert.Equal(double.PositiveInfinity, roads.DistanceKm(a, island));
        Assert.Equal(double.PositiveInfinity, roads.DistanceKm(a, new(-6.5, 106.80)));

        var plan = RoutePlanner.Plan(a, [new("corner", corner, 10), new("end", b, 10)], 100, roads.DistanceKm);
        Assert.Equal(2 * roads.DistanceKm(a, b), Assert.Single(plan.Routes).DistanceKm, 0.01);
        Assert.Contains("island", Assert.Throws<ArgumentException>(() => RoutePlanner.Plan(a, [new("island", island, 1)], 100, roads.DistanceKm)).Message);
    }

    [Fact]
    public void One_way_streets_are_followed_in_their_direction()
    {
        // A square block: three sides are one-way, one of them drawn against its direction, and the west side is open both ways.
        string file = Temp("block.geojson");
        string Road(string mark, string line) => $$"""{"type":"Feature","properties":{"oneway":"{{mark}}"},"geometry":{"type":"LineString","coordinates":{{line}} } }""";
        File.WriteAllText(file, $$"""{"type":"FeatureCollection","features":[{{Road("yes", "[[106.80,-6.20],[106.81,-6.20]]")}},{{Road("yes", "[[106.81,-6.20],[106.81,-6.19]]")}},{{Road("-1", "[[106.80,-6.19],[106.81,-6.19]]")}},{{Road("no", "[[106.80,-6.19],[106.80,-6.20]]")}}]}""");
        var roads = RoadNetwork.Load(file);
        GeoPoint a = new(-6.20, 106.80), b = new(-6.20, 106.81);
        double side = a.DistanceKm(b);
        Assert.Equal(side, roads.DistanceKm(a, b), 0.02);
        Assert.Equal(3 * side, roads.DistanceKm(b, a), 0.05);
        Assert.Equal(4 * side, RoutePlanner.Plan(a, [new("b", b, 1)], 10, roads.DistanceKm).TotalKm, 0.05);
        Assert.Throws<ArgumentException>(() => RoadNetwork.Load(file, oneWayColumn: "direction"));
    }

    [Fact]
    public void Elevation_map_gives_the_known_gradient()
    {
        // Height rises 5 m for every 100 m to the east, on a UTM grid with 10 m pixels.
        const int size = 200;
        var heights = new float[size * size];
        for (int r = 0; r < size; r++) for (int c = 0; c < size; c++) heights[r * size + c] = 100 + (c + 0.5f) * 10 * 0.05f;
        string file = Temp("hill.tif");
        using (var utm = SpatialReference.FromEpsg(32748))
        using (var memory = RasterFactory.FromArray<float>(heights, size, size, GeoTransform.FromOrigin(700_000, 9_315_000, 10, 10), utm))
        using (GdalUtils.Translate(memory, file, new TranslateOptions { Format = "GTiff" })) { }
        GeoPoint Place(double x, double y)
        {
            using var from = SpatialReference.FromEpsg(32748); using var to = SpatialReference.FromEpsg(4326);
            using var t = CoordinateTransformation.Create(from, to);
            var (lon, lat) = t.Transform(x, y);
            return new(lat, lon);
        }
        GeoPoint west = Place(700_200, 9_314_000), east = Place(701_500, 9_314_000);
        var up = ElevationRoad.FromPath(file, [west, east]);
        Assert.Equal(1300, up.Segments.Sum(s => s.Length), 8.0);
        Assert.All(up.Segments, s => Assert.Equal(0.05, s.Grade, 0.002));
        Assert.All(ElevationRoad.FromPath(file, [east, west]).Segments, s => Assert.Equal(-0.05, s.Grade, 0.002));
        Assert.Throws<InvalidDataException>(() => ElevationRoad.FromPath(file, [west, Place(710_000, 9_314_000)]));

        double Fuel(IRoad road) => new SimulationRunner().Run(VehicleScenario.Cruise(VehicleCatalog.Sedan, 60) with { Road = road })[SimulationAnalyzer.FuelConsumption]!.Value;
        Assert.True(Fuel(up) > 1.5 * Fuel(new FlatRoad()));
    }

    [Fact]
    public void Globe_entities_describe_trips_fences_and_routes()
    {
        var t0 = new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero);
        TelemetryPacket[] track = [.. Enumerable.Range(0, 60).Select(i => new TelemetryPacket("B-1", t0.AddSeconds(i / 2 * 2), new(-6.2 + i * 0.0001, 106.8), 40, true))];
        var vehicle = FleetGlobe.Vehicle(new("B-1", t0, t0.AddSeconds(58), 0.65, 40, 0, track));
        Assert.Equal(30, vehicle.SampledPosition!.Times.Count);
        Assert.Equal(106.8, vehicle.SampledPosition.Positions[0].Longitude);
        Assert.Equal(-6.2, vehicle.SampledPosition.Positions[0].Latitude);
        Assert.Equal(3, FleetGlobe.Fence(new("f", "Depot", [new(0, 0), new(0, 1), new(1, 1)])).Polygon!.Positions.Count);
        GeoPoint depot = new(-6.2, 106.8);
        var route = Assert.Single(FleetGlobe.Routes(depot, RoutePlanner.Plan(depot, [new("a", new(-6.21, 106.81), 5)], 10)));
        Assert.Equal(3, route.Polyline!.Positions.Count);
    }

    [Fact]
    public void Interactive_chart_contains_every_series()
    {
        string file = Temp("chart.html");
        InteractiveChart.Save(new("Sales </script>", "Month", "Units", [new("Range", [1, 2], [1, 2], SeriesKind.Band, 1, [3, 4]), new("History", [1, 2], [2, 3])]) { References = [new("Target", 3)] }, file);
        string html = File.ReadAllText(file);
        Assert.Contains("History", html); Assert.Contains("toself", html); Assert.Contains("Target", html);
        Assert.DoesNotContain("Sales </script>", html);
    }

    [Fact]
    public void Imported_shape_gives_a_vehicle_with_its_size()
    {
        string file = Temp("suv.step");
        var suv = VehicleCatalog.All.First(v => v.Category == VehicleCategory.Suv);
        CadExport.ToCad(suv).Save(file);
        var fitted = CadExport.FitDefinition(CadExport.Import(file), VehicleCatalog.Sedan, "from-cad");
        Assert.Equal(suv.Dimensions.OverallLength.Meters, fitted.Dimensions.OverallLength.Meters, 0.05);
        Assert.Equal(suv.Dimensions.Width.Meters, fitted.Dimensions.Width.Meters, 0.05);
        Assert.InRange(fitted.Dimensions.Height.Meters / suv.Dimensions.Height.Meters, 0.85, 1.05);
        Assert.Equal(VehicleCatalog.Sedan.Mass, fitted.Mass);
        Assert.Throws<ArgumentException>(() => CadExport.FitDefinition(new([new(0, 0, 0), new(4400, 1400, 1700)], []), VehicleCatalog.Sedan, "millimetres"));
    }
}

/// <summary>These tests download models the first time. Set AUTOMOTIVE_MODEL_TESTS=1 to run them.</summary>
public class ModelTests
{
    private static bool Enabled => Environment.GetEnvironmentVariable("AUTOMOTIVE_MODEL_TESTS") == "1";

    [Fact]
    public void Eye_tracker_reports_a_missing_face_and_reads_open_eyes()
    {
        if (!Enabled) return;
        using var tracker = new FaceEyeTracker();
        Assert.False(tracker.Read(new byte[320 * 240 * 3], 320, 240, DateTimeOffset.UnixEpoch).FaceVisible);
        // A photo of a person does not belong in the repository, so the test takes one from this machine.
        if (Environment.GetEnvironmentVariable("AUTOMOTIVE_FACE_IMAGE") is not { Length: > 0 } photo) return;
        using var image = MediaPipeNet.Imaging.MPImage.Load(photo);
        var eyes = tracker.Read(image, DateTimeOffset.UnixEpoch);
        Assert.True(eyes.FaceVisible); Assert.InRange(eyes.Closure, 0, 0.6);
    }

    [Fact]
    public void Sentence_model_matches_meaning_across_languages()
    {
        if (!Enabled) return;
        using var embedder = SentenceEmbedder.Load();
        // First values from the Python transformers library with mean pooling.
        Assert.Equal([0.0031, 0.0485, 0.1645, 0.2029], embedder.Embed("Rem berdecit").Take(4).Select(v => Math.Round((double)v, 4)));
        var search = new CaseSearch(embedder);
        search.Add(new("shake", "The engine shakes when idling", "Replaced ignition coil 1"));
        search.Add(new("ac", "The air conditioner does not cool", "Refilled refrigerant"));
        search.Add(new("brake", "Squealing noise when braking", "Replaced brake pads"));
        Assert.Equal("shake", search.Find("Mesin bergetar saat berhenti di lampu merah")[0].Case.Id);
        Assert.Equal("ac", search.Find("AC mobil tidak dingin")[0].Case.Id);
        Assert.Equal("brake", search.Find("Brakes squeal")[0].Case.Id);
    }
}
