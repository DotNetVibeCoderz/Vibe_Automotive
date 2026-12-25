using Automotive.Net.Simulation;
using Automotive.Net.Simulation.Replay;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;
using A = Automotive.Net.Simulation.SimulationAnalyzer;
using S = Automotive.Net.Simulation.SimulationSignals;

namespace Automotive.Net.Tests;

public class SimulationTests
{
    private static SimulationResult Run(VehicleScenario s) { var r = new SimulationRunner().Run(s); Assert.True(r.Status != SimulationStatus.Failed, r.Error); return r; }

    [Fact]
    public void Nedc_has_the_published_length() => Assert.Equal(11.0, DriveCycles.Nedc.DistanceKm, 0.15);

    [Fact]
    public void Sedan_accelerates_and_brakes_like_a_compact_car()
    {
        var r = Run(VehicleScenario.AccelerationAndBraking(VehicleCatalog.Sedan));
        Assert.InRange(r[A.ZeroToHundred]!.Value, 9, 14);
        Assert.InRange(r[A.BrakingDistance]!.Value, 35, 48);
    }

    [Fact]
    public void Consumption_on_the_cycle_is_realistic()
    {
        var sedan = Run(VehicleScenario.FollowCycle(VehicleCatalog.Sedan, DriveCycles.Nedc));
        var hybrid = Run(VehicleScenario.FollowCycle(VehicleCatalog.HybridSuv, DriveCycles.Nedc));
        var ev = Run(VehicleScenario.FollowCycle(VehicleCatalog.ElectricHatch, DriveCycles.Nedc));
        Assert.Equal(DriveCycles.Nedc.DistanceKm, sedan[A.DistanceKm]!.Value, 0.15);
        Assert.InRange(sedan[A.FuelConsumption]!.Value, 4.5, 7.5);
        Assert.InRange(hybrid[A.FuelConsumption]!.Value, 3.5, 6);
        Assert.InRange(ev[A.EnergyConsumption]!.Value, 10, 18);
        // CO2 follows from the fuel: about 23.2 g/km per L/100 km of petrol.
        Assert.Equal(sedan[A.FuelConsumption]!.Value * 23.2, sedan[A.Co2]!.Value, 6.0);
    }

    [Fact]
    public void Every_catalog_vehicle_completes_a_cruise()
    {
        foreach (var v in VehicleCatalog.All)
        {
            var r = Run(VehicleScenario.Cruise(v, 50, 90));
            Assert.True(Math.Abs(r.Signals[S.Speed].Last * (r.Signals[S.Speed].Definition.Unit == "m/s" ? 3.6 : 1) - 50) < 3, v.Id);
        }
    }

    [Fact]
    public void Lane_change_error_grows_on_a_slippery_road()
    {
        var dry = Run(VehicleScenario.DoubleLaneChange(VehicleCatalog.Sedan, 70)); var wet = Run(VehicleScenario.DoubleLaneChange(VehicleCatalog.Sedan, 70, 0.3));
        Assert.InRange(dry[A.PeakLateral]!.Value, 2, 9.8);
        Assert.InRange(dry[A.MaxPathError]!.Value, 0, 1.0);
        Assert.True(wet[A.MaxPathError] > dry[A.MaxPathError]);
        Assert.True(wet[A.PeakLateral] <= 0.32 * 9.81);
    }

    [Fact]
    public void Halving_the_step_barely_changes_the_result()
    {
        var s = VehicleScenario.AccelerationAndBraking(VehicleCatalog.Sedan);
        double a = Run(s)[A.ZeroToHundred]!.Value, b = Run(s with { StepSeconds = s.StepSeconds / 2 })[A.ZeroToHundred]!.Value;
        Assert.Equal(b, a, b * 0.01);
    }

    [Fact]
    public void Sweeps_run_in_order_and_are_deterministic()
    {
        VehicleScenario at(double kg) => VehicleScenario.FollowCycle(VehicleCatalog.ElectricHatch, DriveCycles.Urban, kg);
        var a = SimulationBatch.Sweep([0, 200, 400], at); var b = SimulationBatch.Sweep([0, 200, 400], at);
        Assert.Equal([0, 200, 400], a.Select(p => p.Value));
        Assert.True(a[0].Result[A.EnergyConsumption] < a[2].Result[A.EnergyConsumption]);
        Assert.Equal(a.Select(p => p.Result[A.EnergyConsumption]), b.Select(p => p.Result[A.EnergyConsumption]));
    }

    [Fact]
    public void Cancellation_stops_a_run()
    {
        using var stop = new CancellationTokenSource(); stop.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => new SimulationRunner().Run(VehicleScenario.FollowCycle(VehicleCatalog.Sedan, DriveCycles.Nedc), stop.Token));
    }

    [Fact]
    public void Run_file_round_trips_and_replays()
    {
        var r = Run(VehicleScenario.DoubleLaneChange(VehicleCatalog.Sedan));
        using var file = new MemoryStream();
        RunFile.Save(file, r); file.Position = 0;
        var loaded = RunFile.Load(file);
        Assert.Equal(r.RunId, loaded.RunId);
        Assert.Equal(r.Signals[S.X].Count, loaded.Signals[S.X].Count);
        for (int i = 0; i < loaded.Signals[S.X].Count; i++) Assert.Equal(r.Signals[S.X].Values[i], loaded.Signals[S.X].Values[i], 1e-4); // stored in single precision
        var player = new ReplayPlayer(loaded) { Rate = 2 };
        var frame = player.Advance(1);
        Assert.Equal(2, frame.Time, 6);
        Assert.Equal(r.Signals[S.X].At(2), frame.X, 1e-4);
    }

    [Fact]
    public void Scenes_and_charts_render_without_a_gpu()
    {
        var v = VehicleCatalog.Sedan; var r = Run(VehicleScenario.DoubleLaneChange(v));
        var scene = SceneBuilder.Replay(v, r, cones: true);
        var car = scene.AllNodes.Single(n => n.Name == "vehicle");
        var (p, _) = car.Track!.At((float)scene.Duration);
        Assert.Equal(r.Signals[S.X].Last, p!.Value.X, 0.5);
        Assert.Contains("\"type\":\"mesh\"", scene.ToJson());
        Assert.Contains("\"type\":\"cylinder\"", SceneBuilder.Vehicle(v).ToJson());
        var svg = SvgChart.Render(new("Speed <test>", "Time (s)", "Speed", [ChartSeries.From(r.Signals[S.Speed], "Speed")]));
        System.Xml.Linq.XDocument.Parse(svg);
        Assert.Contains("&lt;test&gt;", svg);
        Assert.Equal([0, 20, 40, 60, 80, 100], ChartLayout.Ticks(0, 100, 5));
        SvgChart.Render(new("Empty", "", "", [new("none", [], [])])); // no data must not fail
        // A limit at the top of the plot keeps its name inside the picture.
        var limited = SvgChart.Render(new("Power", "", "", [new("Power", [0, 1], [0, 80])]) { References = [new("Limit", 100)] });
        Assert.True(double.Parse(System.Text.RegularExpressions.Regex.Match(limited, "y=\"([0-9.]+)\"[^>]*>Limit<").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) > 14);
    }
}
