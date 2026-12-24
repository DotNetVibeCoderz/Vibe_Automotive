using Automotive.Net;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;

// 1. Simulate a car in an urban drive cycle.
var car = VehicleCatalog.All[0];
var run = new SimulationRunner().Run(VehicleScenario.FollowCycle(car, DriveCycles.Urban));
Console.WriteLine($"{car.DisplayName}, {run.ScenarioName}");
foreach (var metric in run.Metrics) Console.WriteLine($"  {metric.Name}: {metric.Value:0.00} {metric.Unit}");

// 2. Draw the speed as an SVG file.
var chart = new ChartModel("Vehicle speed", "Time (s)", "Speed (km/h)", [ChartSeries.From(run.Signals[SimulationSignals.Speed], "Speed")]);
File.WriteAllText("speed.svg", SvgChart.Render(chart));
Console.WriteLine("  Saved speed.svg");

// 3. Scan a virtual vehicle with a misfire. Replace the link to scan a real one.
var vehicle = new VirtualVehicle(Vin.Create("MHK", "GR15S", 2026, "J000123")).Inject(VirtualFault.CylinderOneMisfire);
await using var link = new SimulatedDiagnosticLink(vehicle);
var session = await new DiagnosticService().ScanAsync(link, OperationContext.Simulated(), "car-1");
Console.WriteLine();
Console.WriteLine(DiagnosticReport.ToMarkdown(session));
