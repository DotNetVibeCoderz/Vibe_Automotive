using System.Numerics;
using Automotive.Net.AI;
using Automotive.Net.AI.Forecasting;
using Automotive.Net.AI.RL;
using Automotive.Net.AI.Vision;
using Automotive.Net.Core;
using Automotive.Net.Core.Events;
using Automotive.Net.Dealer;
using Automotive.Net.Fleet;
using Automotive.Net.Manufacturing;
using Automotive.Net.Manufacturing.MES;
using Automotive.Net.Manufacturing.Quality;
using Automotive.Net.Manufacturing.Robotics;
using Automotive.Net.Parts;
using Automotive.Net.Signals;
using Automotive.Net.Telematics;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Tests;

public class OperationsTests
{
    private static readonly RoutingStep Weld = new(10, "Weld", "weld", 4, 10), Paint = new(20, "Paint", "paint", 3, 20);

    [Fact]
    public void Line_balance_respects_takt_and_precedence()
    {
        AssemblyTask[] tasks = [new("a", "A", 40), new("b", "B", 30, "a"), new("c", "C", 50, "a"), new("d", "D", 40, "b", "c"), new("e", "E", 20, "d")];
        Assert.Equal(60, LineBalancer.Takt(480, 480));
        var line = LineBalancer.Balance(tasks, 80);
        var station = line.Stations.SelectMany(s => s.Tasks.Select(t => (t.Id, s.Number))).ToDictionary(x => x.Id, x => x.Number);
        Assert.Equal(5, station.Count);
        Assert.All(line.Stations, s => Assert.True(s.Seconds <= 80));
        foreach (var t in tasks) foreach (var p in t.Predecessors) Assert.True(station[p] <= station[t.Id]);
        Assert.Equal(3, line.Stations.Count); // 180 s of work needs at least three stations
        Assert.ThrowsAny<Exception>(() => LineBalancer.Balance(tasks, 45));
    }

    [Fact]
    public void Schedule_has_no_overlap_and_keeps_routing_order()
    {
        var routings = new Dictionary<string, Routing> { ["body"] = new("body", [Weld, Paint]) };
        var orders = Enumerable.Range(1, 5).Select(i => new ProductionOrder { Id = $"O{i}", ProductId = "body", Quantity = 5 * i, DueMinutes = 200 }).ToList();
        var plan = new ProductionScheduler([new("W1", "Weld 1", "weld"), new("W2", "Weld 2", "weld"), new("P1", "Paint", "paint")], routings).Plan(orders, 100);
        Assert.Equal(10, plan.Operations.Count);
        foreach (var g in plan.Operations.GroupBy(o => o.WorkstationId)) { var s = g.OrderBy(o => o.Start).ToList(); Assert.True(s.Zip(s.Skip(1)).All(p => p.First.End <= p.Second.Start + 1e-9)); }
        foreach (var g in plan.Operations.GroupBy(o => o.OrderId)) { var s = g.OrderBy(o => o.Step.Sequence).ToList(); Assert.True(s[0].End <= s[1].Start + 1e-9); }
        Assert.Equal(plan.Makespan, plan.Operations.Max(o => o.End), 9);
    }

    [Fact]
    public async Task Mes_enforces_the_routing_and_traces_lots()
    {
        var bus = new InMemoryEventBus(); ProductionOrderCompleted? done = null;
        bus.Subscribe<ProductionOrderCompleted>((e, _) => { done = e; return ValueTask.CompletedTask; });
        var mes = new ManufacturingExecution(bus);
        mes.Release(new() { Id = "O1", ProductId = "body", Quantity = 1 }, new("body", [Weld, Paint]));
        mes.StartUnit("O1", "S1");
        mes.Consume("S1", "steel", "LOT-7");
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await mes.CompleteStepAsync("S1", 20, "P1", "op"));
        await mes.CompleteStepAsync("S1", 10, "W1", "op", passed: false);
        await mes.CompleteStepAsync("S1", 10, "W1", "op");
        Assert.Equal(UnitStatus.Completed, await mes.CompleteStepAsync("S1", 20, "P1", "op"));
        Assert.Equal(1, done!.GoodQuantity);
        Assert.Equal("S1", Assert.Single(mes.WhereUsed("LOT-7")).Serial);
        Assert.Equal(0, mes.FirstPassYield());
    }

    [Fact]
    public void Spc_detects_a_shift_and_capability_matches_definition()
    {
        var random = new Random(5);
        double normal() => Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
        List<double[]> stable = [.. Enumerable.Range(0, 40).Select(_ => Enumerable.Range(0, 5).Select(_ => 10 + 0.1 * normal()).ToArray())];
        var cap = Spc.Capability(stable, 9.5, 10.5);
        Assert.InRange(cap.Cp, 1.45, 1.9); Assert.True(cap.Cpk <= cap.Cp);
        var chart = Spc.XbarR(stable);
        Assert.Contains(Spc.Rules([.. chart.Means, 10.3], chart.CenterLine, (chart.Upper - chart.CenterLine) / 3), s => s.Subgroup == 40);
        Assert.Equal(0.9 * 0.95 * 0.98, new Oee(0.9, 0.95, 0.98).Value, 9);
    }

    [Fact]
    public void Robot_inverse_kinematics_returns_to_the_target()
    {
        var arm = RobotArm.Industrial;
        foreach (var target in new[] { Pose.Down(1.6, 0.2, 0.6), Pose.Down(1.3, -0.8, 0.9), Pose.Down(1.9, 0.5, 0.4) })
        {
            var q = arm.Inverse(target, [0, -0.35, 0.35, 0, 1.2, 0]);
            Assert.NotNull(q);
            Assert.True(Vector3.Distance(arm.Forward(q).Position, target.Position) < 1e-3);
            Assert.True(Math.Abs(Quaternion.Dot(arm.Forward(q).Rotation, target.Rotation)) > 0.99999);
        }
        Assert.Null(arm.Inverse(Pose.Down(6, 0, 0), new double[6]));
        var cycle = WeldPlanner.Plan(arm, [new("A", Pose.Down(1.5, 0.3, 0.6)), new("B", Pose.Down(1.7, -0.3, 0.6)), new("far", Pose.Down(9, 0, 0))]);
        Assert.Equal(["far"], cycle.Unreachable);
        double dt = 0.01;
        for (double t = 0; t + dt < cycle.Trajectory.Duration; t += dt)
        {
            var a = cycle.Trajectory.At(t); var b = cycle.Trajectory.At(t + dt);
            for (int j = 0; j < 6; j++) Assert.True(Math.Abs(b[j] - a[j]) / dt <= arm.Joints[j].MaxSpeed * 1.05);
        }
    }

    [Fact]
    public void Dealer_finance_amortises_to_zero()
    {
        var plan = FinancePlan.Create(Money.Idr(200_000_000), 0.08m, 48);
        Assert.InRange(plan.MonthlyPayment.Amount, 4_880_000, 4_885_000);
        Assert.Equal(0, plan.Schedule[^1].Balance.Amount);
        Assert.Equal(200_000_000, plan.Schedule.Sum(i => i.Principal.Amount));
        var stock = new DealerStock();
        stock.Add(new("K1", "sedan", "white", Money.Idr(240_000_000), Money.Idr(265_000_000), new(2026, 1, 1)));
        Assert.Throws<InvalidOperationException>(() => stock.Sell("K1"));
        stock.Reserve("K1"); Assert.Equal(StockStatus.Sold, stock.Sell("K1").Status);
    }

    [Fact]
    public async Task Parts_stock_never_goes_negative_and_fitment_excludes()
    {
        var catalog = SamplePartsCatalog.Create();
        Assert.Equal("GRV-IGN-1510", catalog.Current("GRV-IGN-1505").PartNumber);
        Assert.True(catalog.Fits("GRV-ALT-0900", VehicleCatalog.Sedan));
        Assert.False(catalog.Fits("GRV-ALT-0900", VehicleCatalog.HybridSuv));
        var stock = new PartsInventory();
        stock.Receive("GRV-FLT-0010", "A1", 2);
        Assert.True(stock.TryReserve("GRV-FLT-0010", 2, "WO"));
        Assert.False(stock.TryReserve("GRV-FLT-0010", 1, "WO2"));
        await stock.ConsumeAsync("GRV-FLT-0010", 2, "WO");
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await stock.ConsumeAsync("GRV-FLT-0010", 1, "WO"));
        Assert.Equal(0, stock.OnHand("GRV-FLT-0010"));
    }

    [Fact]
    public void Routes_respect_capacity_and_visit_every_stop_once()
    {
        var random = new Random(2); var depot = new GeoPoint(-6.2, 106.8);
        List<Stop> stops = [.. Enumerable.Range(0, 20).Select(i => new Stop($"S{i}", new(-6.2 + random.NextDouble() * 0.2 - 0.1, 106.8 + random.NextDouble() * 0.2 - 0.1), 100 + random.Next(200)))];
        var plan = RoutePlanner.Plan(depot, stops, 1000);
        Assert.Equal(stops.Select(s => s.Id).Order(), plan.Routes.SelectMany(r => r.Stops).Select(s => s.Id).Order());
        Assert.All(plan.Routes, r => Assert.True(r.LoadKg <= 1000));
        Assert.True(plan.TotalKm < stops.Sum(s => 2 * 1.3 * depot.DistanceKm(s.Position)));
    }

    [Fact]
    public void Routes_use_the_distance_of_each_direction()
    {
        // Stops on a ring road that is open clockwise only; the best route visits them in ring order.
        var depot = new GeoPoint(0, 0);
        List<Stop> stops = [.. new[] { 5, 2, 7, 1, 4, 6, 3 }.Select(i => new Stop($"S{i}", new(0, i), 10))];
        double Clockwise(GeoPoint a, GeoPoint b) => (b.Longitude - a.Longitude + 8) % 8;
        var plan = RoutePlanner.Plan(depot, stops, 1000, Clockwise);
        Assert.Equal(["S1", "S2", "S3", "S4", "S5", "S6", "S7"], Assert.Single(plan.Routes).Stops.Select(s => s.Id));
        Assert.Equal(8, plan.TotalKm, 1e-9);
        // A stop that can be entered but not left has no route.
        Assert.Throws<ArgumentException>(() => RoutePlanner.Plan(depot, stops, 1000, (a, b) => a.Longitude == 7 ? double.PositiveInfinity : Clockwise(a, b)));

        // With random distances the reported length must equal the driven length.
        var random = new Random(3); var km = new Dictionary<(GeoPoint, GeoPoint), double>();
        double Any(GeoPoint a, GeoPoint b) => km.TryGetValue((a, b), out double d) ? d : km[(a, b)] = 1 + random.NextDouble() * 9;
        foreach (var r in RoutePlanner.Plan(depot, stops, 40, Any).Routes)
        {
            GeoPoint[] path = [depot, .. r.Stops.Select(s => s.Position), depot];
            Assert.Equal(path.Zip(path.Skip(1), Any).Sum(), r.DistanceKm, 1e-9);
            Assert.True(r.DistanceKm <= r.Stops.Sum(s => Any(depot, s.Position) + Any(s.Position, depot)) + 1e-9);
        }
    }

    [Fact]
    public void Maintenance_is_due_by_distance_or_date()
    {
        var car = new VehicleInstance { Id = "v", DefinitionId = "sedan", Vin = Vin.Create("MHK", "GR15S", 2026, "J000123"), OdometerKm = 19_500, BuiltOn = new(2025, 1, 1) };
        var plan = MaintenancePlanner.Plan(car, 50, [new("Oil", 10_000, 12, Money.Idr(1)), new("Coolant", 100_000, 12, Money.Idr(1))], [new("v", "Oil", 10_000, new(2025, 12, 1)), new("v", "Coolant", 0, new(2024, 12, 1))], new(2026, 1, 1));
        Assert.Equal(10, plan.Single(p => p.Task == "Oil").DaysLeft);
        Assert.True(plan.Single(p => p.Task == "Coolant").IsOverdue);
    }

    [Fact]
    public void Weibull_fit_recovers_parameters_with_censoring()
    {
        var random = new Random(9); var truth = new WeibullModel(2.4, 90_000);
        var data = Enumerable.Range(0, 3000).Select(_ => { double t = truth.LifeAt(random.NextDouble()); return t > 80_000 ? new LifeObservation(80_000, false) : new(t, true); }).ToList();
        var fit = WeibullModel.Fit(data);
        Assert.Equal(2.4, fit.Shape, 0.12); Assert.Equal(90_000, fit.Scale, 3000.0);
        Assert.InRange(truth.OptimalReplacement(1, 8), 20_000, 60_000);
        Assert.Equal(0.5, truth.FailureProbability(50_000, truth.RemainingLife(50_000)), 6);
        Assert.True(double.IsInfinity(new WeibullModel(0.9, 1000).OptimalReplacement(1, 8)));
    }

    [Fact]
    public void Classifier_and_anomaly_detector_find_the_signal()
    {
        var random = new Random(4);
        var rows = Enumerable.Range(0, 500).Select(_ => { double t = random.NextDouble(), n = random.NextDouble(); return (new[] { t * 100, n }, t + 0.1 * random.NextDouble() > 0.6); }).ToList();
        var c = FailureClassifier.Train(["temperature", "noise"], rows);
        Assert.Equal("temperature", c.Influence[0].Feature);
        Assert.True(rows.Count(r => c.Predict(r.Item1) > 0.5 == r.Item2) > 450);

        var s = new TimeSeries(new SignalDefinition("t", "C"));
        for (int i = 0; i < 1000; i++) s.Append(i, 90 + random.NextDouble() + (i is >= 600 and < 610 ? 12 : 0));
        var a = Assert.Single(AnomalyDetector.Detect(s));
        Assert.Equal(600, a.Start); Assert.Equal(609, a.End);
    }

    [Fact]
    public void Forecasts_beat_naive_on_seasonal_data()
    {
        var random = new Random(6);
        double[] sales = [.. Enumerable.Range(0, 84).Select(i => 200 + 1.5 * i + 40 * Math.Sin(i * Math.PI / 6) + 10 * (random.NextDouble() - 0.5))];
        var (forecast, scores) = Backtest.Best(sales, 6);
        Assert.Equal("Holt-Winters", forecast.Method);
        Assert.True(scores[0].Mase < 0.6);
        Assert.InRange(scores[0].Coverage, 0.7, 1);
        double[] rare = [.. Enumerable.Range(0, 400).Select(i => i % 5 == 0 ? 10.0 : 0)];
        Assert.Equal(1.9, new Croston().Forecast(rare, 3).Values[0], 0.05); // 10 / 5 with the 5% bias correction
        Assert.Throws<ArgumentException>(() => new HoltWinters().Forecast([1, 2, 3], 2));
    }

    [Fact]
    public void Surface_inspector_finds_synthetic_defects()
    {
        int tp = 0, fp = 0, missed = 0;
        for (int seed = 0; seed < 12; seed++)
        {
            var (image, truth) = SyntheticPanel.Create(seed: seed);
            var s = DetectionScore.Compare(new SurfaceInspector().Detect(image), truth);
            tp += s.TruePositives; fp += s.FalsePositives; missed += s.Missed;
        }
        var total = new DetectionScore(tp, fp, missed);
        Assert.True(total.Recall > 0.95, $"{total}"); Assert.True(total.Precision > 0.95, $"{total}");
        Assert.Empty(new SurfaceInspector().Detect(SyntheticPanel.Create(defects: 0).Image));
    }

    [Fact]
    public void Baselines_beat_random_and_supervisor_stops_bad_policies()
    {
        foreach (var (env, baseline) in new (IControlEnvironment, IPolicy)[] { (new EcoDrivingEnvironment(), EcoDrivingEnvironment.Baseline), (new ChargeCoolingEnvironment(), ChargeCoolingEnvironment.Baseline), (new PartsOrderingEnvironment(), PartsOrderingEnvironment.Baseline) })
        {
            var random = new Random(1);
            Assert.True(PolicyEvaluation.Run(env, baseline).MeanReturn > PolicyEvaluation.Run(env, new RulePolicy(_ => random.Next(env.Actions.Count))).MeanReturn, env.Name);
        }
        var eco = new EcoDrivingEnvironment();
        Assert.Equal(0, PolicyEvaluation.Run(eco, EcoDrivingEnvironment.Baseline).MeanResults["Red lights run"]);
        Assert.InRange(PolicyEvaluation.Run(eco, EcoDrivingEnvironment.Baseline).MeanResults["Time (s)"], 110, 260);
        var reckless = new RulePolicy(_ => 4);
        Assert.True(PolicyEvaluation.Run(eco, reckless).MeanResults["Red lights run"] > 1);
        var guarded = new SafetySupervisor(reckless, EcoDrivingEnvironment.Baseline, 5, SafetySupervisor.EcoDrivingRules, int.MaxValue);
        Assert.Equal(0, PolicyEvaluation.Run(eco, guarded).MeanResults["Red lights run"]);
        Assert.True(guarded.InterventionCount > 0);

        var broken = new SafetySupervisor(new RulePolicy(_ => 99), new RulePolicy(_ => 0), 5, [], 3);
        for (int i = 0; i < 3; i++) Assert.Equal(0, broken.Decide([0, 0, 0, 0, 0]));
        Assert.True(broken.IsLatched);
        Assert.Throws<OperationNotPermittedException>(() => guarded.DecideForVehicle(new(OperationMode.Production, "ai"), [0, 0, 0, 0, 0], "cooling fan"));
    }
}
