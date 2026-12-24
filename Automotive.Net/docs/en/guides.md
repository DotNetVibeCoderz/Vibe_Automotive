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
