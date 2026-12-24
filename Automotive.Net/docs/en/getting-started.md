# Getting started

## Get the packages

The packages are not on nuget.org yet. Build them and add the folder as a source:

```powershell
dotnet pack Automotive.Net.slnx -c Release
dotnet nuget add source "$PWD/artifacts/packages" -n automotive-local
```

Then add `Automotive.Net` to a .NET 10 project, or create one from a template:

```powershell
dotnet new install Automotive.Net.Templates
dotnet new automotive-console  -n VehicleStudy
dotnet new automotive-api      -n DiagnosticsApi
dotnet new automotive-blazor   -n VehicleLab
dotnet new automotive-avalonia -n VehicleDesk
```

The API template starts with a virtual vehicle: `POST /vehicles/car-1/scan`, then open `/vehicles/car-1/report`. It keeps sessions in memory and has no sign-in, so add both before you expose it.

## Simulate a vehicle

```csharp
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

var car = VehicleCatalog.Sedan;
var run = new SimulationRunner().Run(VehicleScenario.AccelerationAndBraking(car, 100));
foreach (var m in run.Metrics) Console.WriteLine($"{m.Name}: {m.Value:0.0} {m.Unit}");
```

`VehicleCatalog` has several reference vehicles. Change one with `with`, for example `car with { ModelYear = 2027 }`.

## Save and draw the result

```csharp
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;

var run = new SimulationRunner().Run(VehicleScenario.DoubleLaneChange(VehicleCatalog.Sedan, 80));
using (var csv = new StreamWriter("run.csv")) run.Signals.WriteCsv(csv);
var chart = new ChartModel("Speed", "Time (s)", "Speed (km/h)", [ChartSeries.From(run.Signals[SimulationSignals.Speed], "Speed")]);
File.WriteAllText("speed.svg", SvgChart.Render(chart));
```

## From fault to work order

```csharp
using Automotive.Net;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Parts;
using Automotive.Net.Vehicles;
using Automotive.Net.Workshop;

VehicleDefinition definition = VehicleCatalog.Sedan;
var vehicle = new VehicleInstance { Id = "V-1", DefinitionId = definition.Id, Vin = Vin.Create("MHK", "GR15S", 2026, "J000123"), OdometerKm = 24_310, BuiltOn = new(2026, 1, 10) };
var technician = OperationContext.Simulated("technician-2");

// Scan a virtual vehicle that has a misfire.
await using var link = new SimulatedDiagnosticLink(new VirtualVehicle(vehicle.Vin).Inject(VirtualFault.CylinderOneMisfire));
DiagnosticSession session = await new DiagnosticService().ScanAsync(link, technician, vehicle.Id, vehicle.OdometerKm);

// Turn the recommendations into a work order. Parts in stock are reserved.
PartsCatalog catalog = SamplePartsCatalog.Create();
var inventory = new PartsInventory();
foreach (Part part in catalog.Parts) inventory.Receive(part.PartNumber, "A1", 2);
var workshop = new WorkshopService(catalog, inventory, new InMemoryRepository<WorkOrder>(), new InMemoryRepository<ServiceRecord>());
WorkOrder order = await workshop.OpenAsync(vehicle, definition, "C-1", [.. session.Recommendations.Select(r => new WorkRequest(r.ComponentId, r.Action.En, r.Codes))], session.Id);

Console.WriteLine(ServiceReport.ToMarkdown(order, vehicle, definition, "en"));
```

## See everything

Run the web or desktop gallery. Each sample has inputs, a result and code you can copy.

![Demand forecast in the desktop gallery](../images/desktop-forecast.png)

---

Created by Gravicode Studios, led by Kang Fadhil.
