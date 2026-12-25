# Architecture

```mermaid
flowchart TD
  F[Foundation] --> E[Engineering] & S[Simulation] & L[Electronics] & M[Manufacturing] & B[Business] & I[Intelligence] & V[Visualization]
  E & S & L & M & B & I & V --> A[Adapters: external libraries]
  A --> P[Galleries, command line, your application]
```

## Rules

- Foundation depends on no other module. Engineering does not know dealers or workshops.
- External libraries appear only in `Gravicode.Automotive.Net.Adapters.*`. An application chooses the implementations it needs.
- `VehicleDefinition` is a design. `VehicleInstance` is one physical vehicle with a VIN and history.
- Modules cooperate through identifiers and domain events. The outbox delivers events after a restart, and the receiver ignores duplicates.
- Every hardware contract has a simulator.
- Charts and 3D scenes are data. The web gallery, the desktop gallery and the SVG writer draw the same model.

Units are explicit: quantities such as `Mass` and `Length` carry their unit, and plain numbers name theirs (`OdometerKm`). Scenes use metres with Y up. CAD and Chrono use Z up, and their adapters convert.

## Rust kernels

`Gravicode.Automotive.Net.Native` contains Rust versions of rainflow counting, bulk CAN decoding and downsampling for Windows x64, Linux x64 and macOS. Other systems use the C# versions with the same results. `build-native.ps1` builds the library, and `AUTOMOTIVE_NATIVE=0` turns it off.

## Performance baseline

Short BenchmarkDotNet run on an Intel Core i7-8650U laptop, .NET 10, 25 December 2026. Three iterations per benchmark, so treat small differences as noise.

| Benchmark | Rust | C# |
|---|---|---|
| Rainflow, 100,000 points | 1.5 ms, 0.7 MB | 2.4 ms, 2.3 MB |
| CAN decode, 100,000 frames | 0.27 ms | 0.28 ms |
| Downsample 100,000 to 1,000 points | 0.57 ms | 0.54 ms |

A complete double lane change takes about 3 ms and 123 kB. An urban cycle of 195 s takes about 2 ms and 110 kB. Rust helps rainflow counting; for the other two kernels C# is equally fast.

```powershell
dotnet run -c Release --project benchmarks/Automotive.Net.Benchmarks -- --filter '*'
```

---

Created by Gravicode Studios, led by Kang Fadhil.
