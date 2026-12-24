using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Anthropic;
using Automotive.Net.Adapters.Anthropic;
using Automotive.Net.Adapters.CAD;
using Automotive.Net.Adapters.Charts;
using Automotive.Net.Adapters.Chrono;
using Automotive.Net.Adapters.GravicodeScience;
using Automotive.Net.Adapters.IoTCom;
using Automotive.Net.Adapters.RLNet;
using Automotive.Net.Adapters.ROS2;
using Automotive.Net.Adapters.Sqlite;
using Automotive.Net.Adapters.Three;
using Automotive.Net.AI;
using Automotive.Net.AI.RL;
using Automotive.Net.Core;
using Automotive.Net.Core.Events;
using Automotive.Net.Design;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Manufacturing.Robotics;
using Automotive.Net.Signals;
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;

namespace Automotive.Net.Adapters.Tests;

public class AdapterTests
{
    private static readonly Vin TestVin = Vin.Create("MHK", "GR15S", 2026, "J000123");
    private static string Temp(string name) => Path.Combine(Directory.CreateTempSubdirectory("automotive").FullName, name);

    [Fact]
    public async Task IoTCom_scan_over_a_virtual_can_bus()
    {
        await using var vehicle = await VirtualCanVehicle.StartAsync(TestVin, [new(DtcCode.Parse("P0301"), DtcState.Confirmed), new(DtcCode.Parse("P0171"), DtcState.Pending)]);
        var service = new DiagnosticService();
        var session = await service.ScanAsync(vehicle.Link, OperationContext.Simulated(), "v1");
        Assert.Equal(TestVin.Value, session.Vin);
        Assert.Contains(session.Codes, c => c.Code.Code == "P0301" && c.State == DtcState.Confirmed);
        Assert.Contains(session.Codes, c => c.Code.Code == "P0171" && c.State == DtcState.Pending);
        Assert.True(session.LiveData.Count >= 6);
        Assert.Contains(session.LiveData, r => r.Value == LiveValue.EngineRpm && r.Reading > 400);
        Assert.Equal("GRV-ECM-1500", session.Ecus[0].PartNumber);
        await service.ClearCodesAsync(vehicle.Link, OperationContext.Simulated(), "v1");
        Assert.Empty((await service.ScanAsync(vehicle.Link, OperationContext.Simulated(), "v1")).Codes);
    }

    [Theory]
    [InlineData("stl")]
    [InlineData("glb")]
    [InlineData("step")]
    public void Cad_export_keeps_size_and_orientation(string format)
    {
        string path = Temp($"car.{format}");
        CadExport.ToCad(VehicleCatalog.Sedan).Save(path);
        Assert.True(new FileInfo(path).Length > 1000);
        var (min, max) = CadExport.Import(path).Bounds;
        var body = VehicleGeometryBuilder.Build(VehicleCatalog.Sedan).Body.Bounds;
        Assert.Equal(body.Max.X - body.Min.X, max.X - min.X, 0.05);
        Assert.Equal(VehicleCatalog.Sedan.Dimensions.Height.Meters, max.Y, 0.05);
        Assert.Equal(0, min.Y, 0.03); // wheels touch the ground
    }

    [Fact]
    public async Task Ros2_delivers_the_trajectory_and_enforces_the_mode()
    {
        var arm = RobotArm.Industrial;
        var trajectory = TrajectoryPlanner.Plan(arm, [new double[6], [0.5, 0.1, 0, 0, 0.3, 0]]);
        await using var link = await Ros2RobotLink.CreateAsync("robot/joint_trajectory");
        var received = new TaskCompletionSource<global::ROS2.Net.Msgs.TrajectoryMsgs.JointTrajectory>();
        var node = link.Context.CreateNode("listener");
        using var subscription = node.CreateSubscription<global::ROS2.Net.Msgs.TrajectoryMsgs.JointTrajectory>("robot/joint_trajectory", m => { received.TrySetResult(m); });
        using var stop = new CancellationTokenSource();
        var spin = link.Context.SpinAsync(stop.Token);
        await link.ExecuteAsync(OperationContext.Simulated(), arm, trajectory);
        var message = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(trajectory.Time.Length, message.Points.Count());
        Assert.Equal(6, message.JointNames.Count());
        stop.Cancel();
        try { await spin; } catch (OperationCanceledException) { }
        await Assert.ThrowsAsync<OperationNotPermittedException>(async () => await link.ExecuteAsync(new(OperationMode.Production, "op"), arm, trajectory));
        await Assert.ThrowsAsync<ArgumentException>(() => Ros2RobotLink.CreateAsync(simulated: false));
    }

    [Fact]
    public void Three_renders_a_vehicle_offscreen()
    {
        var pixels = SceneImage.Render(SceneBuilder.Vehicle(VehicleCatalog.Sedan), 640, 400);
        Assert.Equal(640 * 400 * 4, pixels.Length);
        Assert.True(Enumerable.Range(0, 640 * 400).Select(i => (pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 2])).Distinct().Count() > 200);
        string path = Environment.GetEnvironmentVariable("AUTOMOTIVE_SNAPSHOT") ?? Temp("car.png");
        File.WriteAllBytes(path, PngImage.Encode(pixels, 640, 400, 4));
        Assert.True(new FileInfo(path).Length > 5000);
    }

    [Fact]
    public void Charts_write_png_and_svg()
    {
        var chart = new ChartModel("Torque", "Speed (rpm)", "Torque (Nm)", [new("Measured", [1000, 2000, 3000], [90, 130, 120]), new("Range", [1000, 2000, 3000], [80, 120, 110], SeriesKind.Band, 1, [100, 140, 130])]) { References = [new("Limit", 145)] };
        foreach (var ext in new[] { "png", "svg" }) { string p = Temp("c." + ext); ChartImage.Save(chart, p); Assert.True(new FileInfo(p).Length > 1000); }
    }

    [Fact]
    public void Coast_down_identifies_known_road_load()
    {
        const double mass = 1300, area = 2.2, cd = 0.29, crr = 0.011, dt = 0.05;
        var random = new Random(1); var s = new TimeSeries(new SignalDefinition("speed", "km/h"));
        double v = 120 / 3.6;
        for (int i = 0; i < 2400; i++) { if (i % 10 == 0) s.Append(i * dt, v * 3.6 + (random.NextDouble() - 0.5) * 0.4); v -= (0.5 * 1.184 * cd * area * v * v + crr * mass * 9.80665) / mass * dt; }
        var r = SignalScience.IdentifyRoadLoad(s, mass, area);
        Assert.Equal(cd, r.DragCoefficient, 0.01); Assert.Equal(crr, r.RollingResistance, 0.0005);
    }

    [Fact]
    public void Filter_removes_noise_and_spectrum_finds_the_peak()
    {
        var s = new TimeSeries(new SignalDefinition("a", "m/s2"));
        for (int i = 0; i < 4000; i++) s.Append(i / 200.0, Math.Sin(2 * Math.PI * 1.5 * i / 200) + 0.5 * Math.Sin(2 * Math.PI * 40 * i / 200));
        var (f, p) = SignalScience.Spectrum(SignalScience.LowPass(s, 10, 200), 200);
        Assert.Equal(1.5, f[Array.IndexOf(p, p.Max())], 0.3);
        Assert.True(p.Zip(f).Where(x => x.Second > 35).Max(x => x.First) < p.Max() * 1e-4);
    }

    [Fact]
    public async Task Sqlite_survives_a_restart_and_accepts_messages_once()
    {
        string path = Temp("shop.db");
        using (var store = new SqliteStore(path))
        {
            await store.Repository<VehicleDefinition>().SaveAsync(VehicleCatalog.Sedan);
            await store.Repository<VehicleDefinition>().SaveAsync(VehicleCatalog.Sedan with { ModelYear = 2027 });
            await new Outbox(store.Outbox).EnqueueAsync(new VehicleRegistered("v1", "VIN"));
        }
        using var reopened = new SqliteStore(path);
        Assert.Equal(2027, (await reopened.Repository<VehicleDefinition>().FindAsync(VehicleCatalog.Sedan.Id))!.ModelYear);
        Assert.Single(await reopened.Repository<VehicleDefinition>().ListAsync().ToListAsync());
        Assert.Equal(1, await new Outbox(reopened.Outbox).DispatchAsync((_, _) => ValueTask.FromResult(true)));
        Assert.Empty(await reopened.Outbox.PendingAsync(10));
        var id = Guid.NewGuid();
        Assert.True(await reopened.Outbox.TryAcceptAsync(id)); Assert.False(await reopened.Outbox.TryAcceptAsync(id));
    }

    private sealed class StubHandler(string stopReason, string text) : HttpMessageHandler
    {
        public JsonNode? Body; public string? Beta;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(token));
            Beta = string.Join(",", request.Headers.TryGetValues("anthropic-beta", out var v) ? v : []);
            var reply = new JsonObject
            {
                ["id"] = "msg_1", ["type"] = "message", ["role"] = "assistant", ["model"] = "claude-opus-5-6", ["stop_reason"] = stopReason, ["stop_sequence"] = null,
                ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }), ["usage"] = new JsonObject { ["input_tokens"] = 10, ["output_tokens"] = 5 },
            };
            return new(HttpStatusCode.OK) { Content = new StringContent(reply.ToJsonString(), Encoding.UTF8, "application/json") };
        }
    }

    [Fact]
    public async Task Claude_sends_the_schema_and_reports_refusals()
    {
        var session = await new DiagnosticService().ScanAsync(new SimulatedDiagnosticLink(new VirtualVehicle(TestVin).Inject(VirtualFault.WeakAlternator)), OperationContext.Simulated(), "v1");
        var ok = new StubHandler("end_turn", """{"summary":"Weak charging","safeToDrive":true,"hypotheses":[{"cause":"Alternator","confidence":0.7,"evidence":["P0562"],"checks":["Measure voltage"]}]}""");
        var advice = await new DiagnosticAssistant(new ClaudeModel(new AnthropicClient { ApiKey = "test", HttpClient = new(ok) })).ExplainAsync(session);
        Assert.Equal("claude-opus-5-6", advice.Source);
        Assert.Equal("json_schema", (string?)ok.Body!["output_config"]!["format"]!["type"]);
        Assert.Equal("default", (string?)ok.Body["fallbacks"]);
        Assert.Contains("server-side-fallback", ok.Beta);
        Assert.DoesNotContain(TestVin.Value, ok.Body.ToJsonString());

        var refused = await new DiagnosticAssistant(new ClaudeModel(new AnthropicClient { ApiKey = "test", HttpClient = new(new StubHandler("refusal", "")) })).ExplainAsync(session);
        Assert.Equal("knowledge base", refused.Source);
        Assert.Contains("refusal", refused.Warnings[^1]);
    }
}

public class ChronoTests
{
    [Fact]
    public void Chrono_and_managed_engine_agree_on_a_gentle_lane_change()
    {
        var chrono = new ChronoVehicleEngine();
        if (!chrono.IsAvailable) return; // native binaries exist for Windows x64 only
        var scenario = VehicleScenario.DoubleLaneChange(VehicleCatalog.Sedan, 50);
        var a = new SimulationRunner(chrono).Run(scenario); var b = new SimulationRunner().Run(scenario);
        Assert.True(a.Status != SimulationStatus.Failed, a.Error);
        Assert.InRange(a[SimulationAnalyzer.MaxPathError]!.Value, 0, 0.6);
        Assert.InRange(ValidationReport.Compare(b.Signals[SimulationSignals.Y], a.Signals[SimulationSignals.Y]).Rmse, 0, 0.15);
        Assert.InRange(a[SimulationAnalyzer.PeakLateral]!.Value / b[SimulationAnalyzer.PeakLateral]!.Value, 0.8, 1.25);
        Assert.Equal(b.Signals[SimulationSignals.Speed].Statistics().Mean, a.Signals[SimulationSignals.Speed].Statistics().Mean, 1.0);
    }
}

public class RLNetTests
{
    [Fact]
    public void RLNet_learns_to_order_parts()
    {
        var run = RLNetTraining.Train(() => new PartsOrderingEnvironment(), 60_000);
        var env = new PartsOrderingEnvironment(); var random = new Random(1);
        double trained = PolicyEvaluation.Run(env, run.Policy).MeanReturn, chance = PolicyEvaluation.Run(env, new RulePolicy(_ => random.Next(4))).MeanReturn;
        Assert.True(trained > chance + 30, $"trained {trained:0.0}, random {chance:0.0}, rule {PolicyEvaluation.Run(env, PartsOrderingEnvironment.Baseline).MeanReturn:0.0}");
    }
}
