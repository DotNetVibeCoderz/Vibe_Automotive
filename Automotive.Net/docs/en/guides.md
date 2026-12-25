# Guides

## Safety and operation modes

| Mode | Read | Clear codes | Write or actuate |
|---|---|---|---|
| `Simulation` | Yes | Yes | Yes |
| `ReadOnlyDiagnostics` | Yes | No | No |
| `Production` | Yes | With an authorization | No |
| `AuthorizedEngineering` | Yes | With an authorization | With an authorization |

```csharp
using Automotive.Net;
using Automotive.Net.Core;

var context = new OperationContext(OperationMode.AuthorizedEngineering, "engineer-7", AuthorizationId: "ENG-2026-041");
var audit = new AuditTrail();
bool allowed = DefaultSafetyPolicy.Instance.IsAllowed(context, VehicleAction.WriteParameter, out string reason);
audit.Append(context, "WriteParameter", "vehicle V-1", allowed);
bool untouched = audit.Verify();
```

The audit trail links every entry to the one before it, so later changes are detected. The authorization reference is recorded, not verified: connect your own approval system by implementing `ISafetyPolicy`.

A learned policy never controls a vehicle directly. `SafetySupervisor` checks each action and uses a safe baseline when a rule is broken.

## Scan a vehicle over CAN

```csharp
using Automotive.Net;
using Automotive.Net.Adapters.IoTCom;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;

await using var vehicle = await VirtualCanVehicle.StartAsync(Vin.Create("MHK", "GR15S", 2026, "J000123"), [new(DtcCode.Parse("P0301"), DtcState.Confirmed)]);
var session = await new DiagnosticService().ScanAsync(vehicle.Link, OperationContext.Simulated(), "V-1");
```

For a real vehicle, pass the CAN bus of your interface from IoTCom.Net to `IoTComDiagnosticLink` with `simulated: false`, and use `OperationMode.ReadOnlyDiagnostics`. This has been tested on a virtual bus only. Try it first on a stationary vehicle.

## Simulate with Chrono

```csharp
using Automotive.Net.Adapters.Chrono;
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

var chrono = new ChronoVehicleEngine();
var runner = chrono.IsAvailable ? new SimulationRunner(chrono) : new SimulationRunner();
var run = runner.Run(VehicleScenario.DoubleLaneChange(VehicleCatalog.Sedan, 50));
```

The built-in engine is fast and runs everywhere. Chrono models the whole vehicle in 3D and is slower. In a gentle lane change at 50 km/h the two paths differ by at most 0.15 m RMS.

## Keep data

```csharp
using Automotive.Net.Adapters.Sqlite;
using Automotive.Net.Vehicles;

using var store = new SqliteStore("workshop.db");
var vehicles = store.Repository<VehicleDefinition>();
await vehicles.SaveAsync(VehicleCatalog.Sedan);
```

## Export CAD

```csharp
using Automotive.Net.Adapters.CAD;
using Automotive.Net.Vehicles;

CadExport.ToCad(VehicleCatalog.Sedan).Save("sedan.step");
```

The extension selects the format: `.step`, `.stl`, `.glb`, `.obj` or `.3mf`.

## Diagnostic assistant and language models

Without a model, `DiagnosticAssistant` uses the built-in knowledge base and works offline. With a model it still checks the answer: evidence that is not in the session is removed, a cause without evidence gets at most 20% confidence, and an unusable answer falls back to the knowledge base. The VIN is never sent.

```csharp
using Automotive.Net;
using Automotive.Net.Adapters.Anthropic;
using Automotive.Net.AI;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;

await using var link = new SimulatedDiagnosticLink(new VirtualVehicle(Vin.Create("MHK", "GR15S", 2026, "J000123")).Inject(VirtualFault.CylinderOneMisfire));
var session = await new DiagnosticService().ScanAsync(link, OperationContext.Simulated(), "V-1");
var advice = await new DiagnosticAssistant(new ClaudeModel()).ExplainAsync(session, "shakes at idle");
foreach (var h in advice.Hypotheses) Console.WriteLine($"{h.Confidence:0%} {h.Cause}");
```

Sign in for Claude:

```shell
ant auth login   # or set ANTHROPIC_API_KEY, ant CLI: https://platform.claude.com/docs/en/cli-sdks-libraries/cli/quickstart
```

Set `ANTHROPIC_WORKSPACE_ID` as well when the key is not tied to a workspace. `ClaudeModel` uses `claude-opus-5-6` unless you pass another model. That model needs 30-day data retention at Anthropic; with zero data retention pass `claude-opus-5-5`. When a safety classifier declines a request, the service may answer with its recommended fallback model, and `advice.Source` shows which model answered.

`OpenAiCompatibleModel` connects Azure OpenAI, DeepSeek and local servers such as Ollama.

## Use real roads

```csharp
using Automotive.Net.Adapters.GDAL;
using Automotive.Net.Adapters.GeoPandas;
using Automotive.Net.Fleet;
using Automotive.Net.Simulation;
using Automotive.Net.Telematics;
using Automotive.Net.Vehicles;

GeoPoint depot = new(-6.200, 106.800);
Stop[] stops = [new("S-1", new(-6.210, 106.820), 300), new("S-2", new(-6.190, 106.830), 450)];

// Road lines from GeoJSON, Shapefile or GeoPackage give real distances.
var roads = RoadNetwork.Load("roads.geojson");
RoutePlan plan = RoutePlanner.Plan(depot, stops, capacityKg: 1000, roads.DistanceKm);

// An elevation map gives the gradients along a path.
var road = ElevationRoad.FromPath("elevation.tif", [depot, stops[0].Position]);
var run = new SimulationRunner().Run(VehicleScenario.Cruise(VehicleCatalog.Truck, 50) with { Road = road });
```

`RoutePlanner` asks for the distance of each direction, so one-way streets count. `RoadNetwork` reads them from a column named `oneway`, as in OpenStreetMap; pass `oneWayColumn` for another name. Places more than 1 km from a road count as unreachable; change this with `maxSnapKm`.

## Watch for a tired driver

```csharp
using Automotive.Net.Adapters.MediaPipe;
using Automotive.Net.Telematics;

using var tracker = new FaceEyeTracker();
var monitor = new AttentionMonitor();

byte[] frame = new byte[640 * 480 * 3]; // RGB pixels from your camera
AttentionState state = monitor.Add(tracker.Read(frame, 640, 480, DateTimeOffset.UtcNow));
if (state.Attention is DriverAttention.Tired or DriverAttention.Microsleep) Console.WriteLine("Take a break.");
```

The monitor measures how much of the last minute the eyes were closed. It needs ten seconds of video before it gives an answer. The first use downloads the face model; after that, frames are processed on the device and are not stored. This is an aid and not a safety system: it was tested with artificial samples and one photo, not with drivers.

## Find similar repairs

```csharp
using Automotive.Net.AI;

var search = new CaseSearch();
search.Add(new("WO-17", "Engine shakes at idle", "Replaced ignition coil 1"));
foreach (CaseMatch match in search.Find("the engine is shaking")) Console.WriteLine($"{match.Case.Resolution} ({match.Similarity:P0})");
```

The default search compares spelling and works offline. For meaning across languages, pass `SentenceEmbedder.Load()` from `Gravicode.Automotive.Net.Adapters.HFNet`. It downloads a model of about 470 MB once. Short phrases can still match the wrong case, so show the results as suggestions.

## Start a definition from CAD

```csharp
using Automotive.Net.Adapters.CAD;
using Automotive.Net.Vehicles;

VehicleDefinition fitted = CadExport.FitDefinition(CadExport.Import("body.step"), VehicleCatalog.Sedan, "my-car");
```

A shape only gives length, width and height. Wheelbase, track, ground clearance and frontal area are scaled from the template, and mass and drivetrain are copied from it. Check them before engineering use.

## Run the operations application

`apps/Automotive.Net.Operations` is a web application for a workshop, a battery pack line and a fleet. A service booked for a vehicle becomes a work order, and completing it restarts the service interval. Data is kept in one SQLite file.

![Workshop board](../images/operations-workshop.png)

```powershell
dotnet run --project apps/Automotive.Net.Operations      # http://localhost:5220
```

Settings are in `appsettings.json`: `Areas` selects the applications of this host, for example only `factory`; `Database` sets the file; `SampleData` fills an empty database.

### Accounts

On the first start the console shows a setup code. Open `/setup`, enter the code and create the first account. This account is a manager: it can use every area, and adds other people on the People page.

- Each person gets access to the workshop, the factory, the fleet or all of them. Their name goes into the history of orders and units.
- Changing a password, removing a person or taking away access also takes effect in pages that are already open.
- After five wrong passwords an account pauses for five minutes.
- `SetupCode` sets a fixed setup code for automatic installation.

Passwords are stored as hashes in the same SQLite file. The application listens on localhost over HTTP. Before you open it to a network, put it behind HTTPS, because passwords and sessions would otherwise travel unencrypted.

## Add samples to the galleries

Reference `Automotive.Net.Gallery.Core`, implement `IGalleryPlugin` and put the DLL in the `plugins` folder beside the gallery. Plugins run with full trust, so install only those you trust.

```csharp
using Automotive.Net.Gallery;

public sealed class MyPlugin : IGalleryPlugin
{
    public IEnumerable<GallerySample> Samples =>
    [
        new("stopping-distance", Workspace.Mechanical, new("Stopping distance", "Jarak berhenti"), new("Speed against distance.", "Kecepatan terhadap jarak."),
            [new NumberParameter("speed", new("Speed", "Kecepatan"), 20, 120, 5, 60, "km/h")],
            (input, _) => Task.FromResult(new SampleOutput
            {
                Metrics = [new(input.T("Distance", "Jarak"), $"{Math.Pow(input.Number("speed") / 3.6, 2) / (2 * 8):0.0}", "m")],
            }))
        { Code = "double distance = Math.Pow(speed / 3.6, 2) / (2 * 8);" },
    ];
}
```

---

Created by Gravicode Studios, led by Kang Fadhil.
