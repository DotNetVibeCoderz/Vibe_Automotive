# Panduan

## Keselamatan dan mode operasi

| Mode | Baca | Hapus kode | Tulis atau gerakkan |
|---|---|---|---|
| `Simulation` | Ya | Ya | Ya |
| `ReadOnlyDiagnostics` | Ya | Tidak | Tidak |
| `Production` | Ya | Dengan otorisasi | Tidak |
| `AuthorizedEngineering` | Ya | Dengan otorisasi | Dengan otorisasi |

```csharp
using Automotive.Net;
using Automotive.Net.Core;

var context = new OperationContext(OperationMode.AuthorizedEngineering, "engineer-7", AuthorizationId: "ENG-2026-041");
var audit = new AuditTrail();
bool allowed = DefaultSafetyPolicy.Instance.IsAllowed(context, VehicleAction.WriteParameter, out string reason);
audit.Append(context, "WriteParameter", "vehicle V-1", allowed);
bool untouched = audit.Verify();
```

Jejak audit menghubungkan setiap catatan dengan catatan sebelumnya, sehingga perubahan belakangan terdeteksi. Nomor otorisasi dicatat, tetapi tidak diverifikasi: hubungkan sistem persetujuan Anda dengan mengimplementasikan `ISafetyPolicy`.

Kebijakan hasil pembelajaran tidak pernah mengendalikan kendaraan secara langsung. `SafetySupervisor` memeriksa setiap tindakan dan memakai kebijakan dasar yang aman bila aturan dilanggar.

## Memindai kendaraan lewat CAN

```csharp
using Automotive.Net;
using Automotive.Net.Adapters.IoTCom;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;

await using var vehicle = await VirtualCanVehicle.StartAsync(Vin.Create("MHK", "GR15S", 2026, "J000123"), [new(DtcCode.Parse("P0301"), DtcState.Confirmed)]);
var session = await new DiagnosticService().ScanAsync(vehicle.Link, OperationContext.Simulated(), "V-1");
```

Untuk kendaraan nyata, berikan bus CAN dari antarmuka IoTCom.Net Anda ke `IoTComDiagnosticLink` dengan `simulated: false`, dan pakai `OperationMode.ReadOnlyDiagnostics`. Ini baru diuji pada bus virtual. Coba lebih dulu pada kendaraan yang diam.

## Simulasi dengan Chrono

```csharp
using Automotive.Net.Adapters.Chrono;
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

var chrono = new ChronoVehicleEngine();
var runner = chrono.IsAvailable ? new SimulationRunner(chrono) : new SimulationRunner();
var run = runner.Run(VehicleScenario.DoubleLaneChange(VehicleCatalog.Sedan, 50));
```

Mesin bawaan cepat dan berjalan di semua sistem. Chrono memodelkan seluruh kendaraan dalam 3D dan lebih lambat. Pada pindah lajur ringan 50 km/jam, selisih kedua lintasan paling besar 0,15 m RMS.

## Menyimpan data

```csharp
using Automotive.Net.Adapters.Sqlite;
using Automotive.Net.Vehicles;

using var store = new SqliteStore("workshop.db");
var vehicles = store.Repository<VehicleDefinition>();
await vehicles.SaveAsync(VehicleCatalog.Sedan);
```

## Ekspor CAD

```csharp
using Automotive.Net.Adapters.CAD;
using Automotive.Net.Vehicles;

CadExport.ToCad(VehicleCatalog.Sedan).Save("sedan.step");
```

Ekstensi menentukan format: `.step`, `.stl`, `.glb`, `.obj`, atau `.3mf`.

## Asisten diagnostik dan model bahasa

Tanpa model, `DiagnosticAssistant` memakai basis pengetahuan bawaan dan bekerja offline. Dengan model pun jawabannya tetap diperiksa: bukti yang tidak ada di sesi dihapus, penyebab tanpa bukti mendapat keyakinan paling tinggi 20%, dan jawaban yang tidak dapat dipakai diganti basis pengetahuan. VIN tidak pernah dikirim.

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

Masuk untuk Claude:

```shell
ant auth login   # or set ANTHROPIC_API_KEY, ant CLI: https://platform.claude.com/docs/en/cli-sdks-libraries/cli/quickstart
```

Atur juga `ANTHROPIC_WORKSPACE_ID` bila kunci tidak terikat pada satu workspace. `ClaudeModel` memakai `claude-opus-5-6` kecuali Anda memberi model lain. Model itu memerlukan retensi data 30 hari di Anthropic; dengan zero data retention pakai `claude-opus-5-5`. Bila pengklasifikasi keselamatan menolak permintaan, layanan dapat menjawab dengan model cadangan yang disarankannya, dan `advice.Source` menunjukkan model yang menjawab.

`OpenAiCompatibleModel` menghubungkan Azure OpenAI, DeepSeek, dan server lokal seperti Ollama.

## Menambah contoh ke galeri

Referensikan `Automotive.Net.Gallery.Core`, implementasikan `IGalleryPlugin`, lalu letakkan DLL di folder `plugins` di samping galeri. Plugin berjalan dengan kepercayaan penuh, jadi pasang hanya yang Anda percayai.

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

Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
