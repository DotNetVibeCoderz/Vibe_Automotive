# Progress

State on 25 December 2026, version 0.1.0. [PLAN.md](PLAN.md) lists what comes next.

## Acceptance criteria from the design

| # | Criterion | State | Evidence |
|---|---|---|---|
| 1 | Core packages build and are tested | Done | Release build without warnings, 63 domain tests |
| 2 | Virtual vehicle and ECU simulator | Done | `VirtualVehicle`, `VirtualCanVehicle` |
| 3 | A vehicle dynamics scenario runs | Done | Built-in engine and Chrono agree within 0.15 m RMS in a gentle lane change |
| 4 | Results can be shown and exported | Done | Galleries, SVG, CSV, run files |
| 5 | Diagnostic session writes a report | Done | Markdown and HTML |
| 6 | Workshop opens a work order from diagnostics | Done | Sample `service-workflow` |
| 7 | Production order is traceable to components | Done | Sample `traceability` |
| 8 | Optional adapters do not burden Core | Done | Adapters are separate packages |
| 9 | Integration tests and benchmark baseline | Done | 13 adapter tests, baseline in the architecture guide |
| 10 | README, API docs, samples, migration guide | Done | English and Indonesian; the API reference is English only |

## Checks

| Check | Result |
|---|---|
| Domain tests, with and without Rust | 63 of 63 in both modes |
| Adapter tests | 13 of 13, also in a clean copy with every package from nuget.org |
| Gallery and documentation tests | 87 of 87 |
| Desktop gallery, every sample opened | 41 samples, 0 failures |
| Web gallery in Chromium | Light, dark, English, Indonesian, 390 to 1440 px wide |
| Templates and command line tool, from the packed packages | All four templates build and run; the tool installs and runs |
| Language models, live with virtual vehicle data | Azure OpenAI, DeepSeek and Claude answered |

## Not verified

- Physical hardware: no vehicle, CAN interface or robot was connected.
- Linux and macOS. The CI workflow has not run yet.
- Simulation results against measurements of a real vehicle.
- Local language model servers.

## Not included

Adapters for HF.Net, MediaPipeNet, GDAL.Net, GeoPandas.Net, Cesium.Net and Visual.Net, and separate workshop, factory and fleet applications. See the plan.

Created by Gravicode Studios, led by Kang Fadhil. Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.

## In progress on branch `automotive-net-next` (planned for 0.2.0)

- Tested: adapters Plotly, GeoPandas, GDAL and Cesium, and `CadExport.FitDefinition` (5 tests); `AttentionMonitor`, `CaseSearch` (domain tests).
- MediaPipe eye tracker tested with a downloaded model and one photo. HFNet embeddings equal the Python reference; the default model does not match every short Indonesian phrase ("Rem berdecit").
- `apps/Automotive.Net.Operations`: the three pages open in both languages. Its forms, restart recovery and layout are not tested yet, and it has no sign-in, so it listens on localhost only.
- Missing: tests for Operations, docs in both languages, API reference, changelog, version number.
