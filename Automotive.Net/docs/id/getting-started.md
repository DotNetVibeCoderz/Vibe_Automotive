# Memulai

## Mendapatkan paket

Paket belum tersedia di nuget.org. Bangun paketnya, lalu tambahkan foldernya sebagai sumber:

```powershell
dotnet pack Automotive.Net.slnx -c Release
dotnet nuget add source "$PWD/artifacts/packages" -n automotive-local
```

Setelah itu tambahkan `Automotive.Net` ke proyek .NET 10, atau buat proyek dari template:

```powershell
dotnet new install Automotive.Net.Templates
dotnet new automotive-console  -n VehicleStudy
dotnet new automotive-api      -n DiagnosticsApi
dotnet new automotive-blazor   -n VehicleLab
dotnet new automotive-avalonia -n VehicleDesk
```

Template API dimulai dengan kendaraan virtual: `POST /vehicles/car-1/scan`, lalu buka `/vehicles/car-1/report`. Sesi disimpan di memori dan belum ada login, jadi tambahkan keduanya sebelum dibuka ke publik.

## Menyimulasikan kendaraan

```csharp
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

var car = VehicleCatalog.Sedan;
var run = new SimulationRunner().Run(VehicleScenario.AccelerationAndBraking(car, 100));
foreach (var m in run.Metrics) Console.WriteLine($"{m.Name}: {m.Value:0.0} {m.Unit}");
```

`VehicleCatalog` memuat beberapa kendaraan acuan. Ubah dengan `with`, misalnya `car with { ModelYear = 2027 }`.

## Menyimpan dan menggambar hasil

```csharp
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;

var run = new SimulationRunner().Run(VehicleScenario.DoubleLaneChange(VehicleCatalog.Sedan, 80));
using (var csv = new StreamWriter("run.csv")) run.Signals.WriteCsv(csv);
var chart = new ChartModel("Speed", "Time (s)", "Speed (km/h)", [ChartSeries.From(run.Signals[SimulationSignals.Speed], "Speed")]);
File.WriteAllText("speed.svg", SvgChart.Render(chart));
```

## Dari gangguan ke work order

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

## Melihat semuanya

Jalankan galeri web atau desktop. Setiap contoh memiliki input, hasil, dan kode yang dapat disalin.

![Peramalan permintaan di galeri desktop](../images/desktop-forecast.png)

---

Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
