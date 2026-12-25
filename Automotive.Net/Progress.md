# Progress

State on 25 December 2026, version 0.3.0. [PLAN.md](PLAN.md) lists what comes next.

## Acceptance criteria from the design

| # | Criterion | State | Evidence |
|---|---|---|---|
| 1 | Core packages build and are tested | Done | Release build without warnings, 66 domain tests |
| 2 | Virtual vehicle and ECU simulator | Done | `VirtualVehicle`, `VirtualCanVehicle` |
| 3 | A vehicle dynamics scenario runs | Done | Built-in engine and Chrono agree within 0.15 m RMS in a gentle lane change |
| 4 | Results can be shown and exported | Done | Galleries, SVG, CSV, run files |
| 5 | Diagnostic session writes a report | Done | Markdown and HTML |
| 6 | Workshop opens a work order from diagnostics | Done | Sample `service-workflow` |
| 7 | Production order is traceable to components | Done | Sample `traceability` |
| 8 | Optional adapters do not burden Core | Done | Adapters are separate packages |
| 9 | Integration tests and benchmark baseline | Done | 27 adapter tests, baseline in the architecture guide |
| 10 | README, API docs, samples, migration guide | Done | English and Indonesian; the API reference is English only |

## Checks

| Check | Result |
|---|---|
| Domain tests, with and without Rust | 66 of 66 in both modes, on Windows, Linux and macOS |
| Adapter tests | 27 of 27 on Windows. Linux and macOS run them without the 3D rendering test and without the downloaded models |
| Gallery and documentation tests | 93 of 93 |
| Desktop gallery, every sample opened | 44 samples, 0 failures |
| Web gallery in Chromium | Light, dark, English, Indonesian, 390 to 1440 px wide |
| Operations application | Service tests with restart, and browser runs of booking, repair with a missing part, production, tracing, accounts and lost access |
| Eye tracker and sentence model | Run locally with the downloaded models. The eye tracker saw one photo; the sentence vectors equal the Python library |
| Templates and command line tool, from the packed packages | All four templates build and run; the tool installs and runs |
| Language models, live with virtual vehicle data | Azure OpenAI, DeepSeek and Claude answered |

## Not verified

- Physical hardware: no vehicle, CAN interface or robot was connected.
- The desktop gallery on Linux and macOS. CI builds it there but does not open it.
- Driver monitoring with real drivers, and sentence search on real workshop texts.
- Simulation results against measurements of a real vehicle.
- Local language model servers.

Created by Gravicode Studios, led by Kang Fadhil. Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.

