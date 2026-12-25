# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Status

Version 0.2.0 is on nuget.org. Package IDs are `Gravicode.<project name>`, because the prefix `Automotive.*` is reserved by another owner; namespaces and assemblies stay `Automotive.Net.*`. `Progress.md` lists what was verified and how, and `PLAN.md` what comes next.

- `Automotive.Net.txt`: the product brief (Indonesian).
- `solution-design.md`: the original design (Indonesian). Its ~100 packages were combined into about 40; `docs/en/migration.md` maps the names. Where they differ, the code is right.

## What this is

Automotive.Net is a modular .NET 10 framework (many NuGet packages, one repository) covering vehicle engineering, simulation, diagnostics, manufacturing, AI and automotive business. It is a **domain framework on top of existing Gravicode libraries**: it owns domain models, workflows and orchestration, and the supporting libraries own physics, protocols, numerics and rendering.

## Commands

```powershell
dotnet build Automotive.Net.slnx
dotnet test tests/Automotive.Net.Tests                       # fast, domain modules
dotnet test tests/Automotive.Net.Gallery.Tests               # samples and code blocks in the docs
$env:AUTOMOTIVE_MODEL_TESTS = '1'                             # adapter tests also download and run the face and sentence models
dotnet test tests/Automotive.Net.Adapters.Tests              # external libraries, about 40 s, needs a GPU
dotnet test tests/<Project> --filter "FullyQualifiedName~ClassName.MethodName"
$env:AUTOMOTIVE_NATIVE = '0'                                 # run without the Rust kernels
dotnet run --project apps/Automotive.Net.Gallery.Web         # http://localhost:5210
dotnet run --project apps/Automotive.Net.Gallery.Desktop -- --check   # opens every sample; also --sample, --theme, --lang, --screenshot
dotnet run --project apps/Automotive.Net.Operations          # http://localhost:5220, accounts, setup code in the console
dotnet run --project tools/Automotive.Net.ApiDocs -- docs/api         # regenerate the API reference
./pack.ps1; ./tools/verify-packages.ps1                      # pack to artifacts/packages, then build new projects from it
./build-native.ps1                                           # Rust kernels
```

The web 3D viewer is bundled: after editing `client/viewer.js` run `npm run build` in `apps/Automotive.Net.Gallery.Web/client`.

Package versions are central (`Directory.Packages.props`). Other Gravicode projects on this machine are used only through their packages on nuget.org, never through project references or local feeds.

## Release

The workflow is `.github/workflows/automotive-net.yml` in the root of the Vibe_Automotive monorepo. It builds the Rust kernels for four targets and tests on Windows, Linux and macOS. Publishing a GitHub Release with the tag `automotive-net-v<version>` pushes the packages to nuget.org with the `NUGET_API_KEY` repository secret. Before a release set `VersionPrefix` in `Directory.Build.props`, the default version in the four `template.json` files, and the changelog. Published versions cannot be replaced.

## Gallery

`apps/Automotive.Net.Gallery.Core` holds the samples for both galleries and for `automotive run`. A sample shows the source between `// <code id>` and `// </code>` in its own file, so the displayed code is the code that ran. Charts (`ChartModel`) and scenes (`SceneModel`) are data; `SvgChart`, `ChartControl`, `viewer.js` and `ThreeSceneBinding` draw them.

## Architecture rules

Layers: Foundation → Engineering, Simulation, Electronics, Manufacturing, Intelligence, Business → Applications. Code goes under `src/<Layer>/`, with `src/Adapters/`, `apps/`, `tests/`, `benchmarks/`, `templates/`, `tools/` and `docs/` alongside (design §11).

- Foundation depends on no other module; domain modules depend on Foundation.
- Engineering modules must not reference dealer or workshop modules. Cross-domain communication goes through application services, domain events and shared identifiers.
- External libraries are referenced only from adapters, which implement domain contracts. Applications choose implementations through DI. Optional adapters must not add dependencies to Core.
- `VehicleDefinition` (a design/model) and `VehicleInstance` (a physical vehicle with VIN, history and condition) are separate types.
- Every hardware integration needs a simulator, and applications must work offline.
- Simulation, read-only diagnostics, authorized engineering and production operation are explicit, distinct modes. RL output must pass a safety supervisor before physical control, and AI output is a recommendation. Never claim certification to a standard.
- Public API is C#. Rust (C ABI) is for performance-critical low-level code only.

## Supporting libraries

Reuse these before writing or adding an alternative. The local checkouts are for reading; reference the NuGet packages. All are checked out under `C:\experiment\VibeCoding\`, including the three that design §19 calls unverifiable. Most have a `CLAUDE.md` describing their architecture; read it before writing an adapter. Package IDs often differ from the names in the design (NuGet state checked 2026-12-25):

| Purpose | Local path | NuGet package |
|---|---|---|
| Vehicle physics | `Vibe_Physics\Chrono.Net` | `Chrono.Net` (on nuget.org since 2026-12-25; native binaries are Windows x64 only) |
| CAN, ISO-TP, UDS, OBD-II, `EcuSimulator` | `Vibe_IoT\IoTComNet` | `IoTCom.Net.*` (preview versions), e.g. `IoTCom.Net.Protocols.Uds` |
| Numerics, DataFrame, ML | `Vibe_ML\GravicodeScience` | `Gravicode.Science.*` (`GraviNum`, `SciNet`, ...) |
| 3D on desktop | `Vibe_Graphics\ThreeNet` | `ThreeNet`, `ThreeNet.Avalonia` (not `Three.Net`) |
| Charts | `Vibe_Charting\Visual.Net` | `Gravicode.Visual.Net.*`, `Gravicode.Plotly.Net`, `Gravicode.Matplotlib.Net` |
| Reinforcement learning | `Vibe_Library\RLNet` | `Gravicode.RLNet` (**`RLNet` on NuGet is an unrelated package**) |
| Transformers / LLM | `Vibe_ML\HF.Net` | `Gravicode.HFNet.*` |
| Vision | `Vibe_ML\MediaPipeNet` | `Gravicode.MediaPipeNet` |
| CAD | `Vibe_CAD\Gravicode.CAD` | `Gravicode.CAD.*` |
| Robotics | `Vibe_Robotics\ROS2.Net` | `ROS2.Net.*` |
| Geospatial | `Vibe_Components\{GDAL.Net,GeoPandas.Net,Cesium.Net}` | `Gravicode.GDAL.Net`, `GeoPandas.Net`, `Cesium.Net` |
| Scene graph | `Vibe_Components\OpenSceneGraph.Net` | `OpenSceneGraph.Net` |

Coordinate systems differ: Gravicode.CAD and OpenSceneGraph.Net are Z-up, ThreeNet is Y-up. Convert at the adapter boundary.

## Required deliverables and conventions (from the brief)

- Documentation is bilingual, English and Bahasa Indonesia (`README.md` and `README.id.md`), with screenshots in the README and docs.
- Docs and applications must carry the credit "Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil" (English: "Created by Gravicode Studios, led by Kang Fadhil").
- Keep `PLAN.md` (roadmap) and `Progress.md` (development tracking) up to date.
- Build an **Automotive.Net Gallery** showing use cases with sample code, for web (Blazor, 3D via Three.js) and desktop (Avalonia UI, 3D via ThreeNet). Use the `frontend-design` skill for its UI.
- Also ship `dotnet new` templates, a CLI tool, and a NuGet package icon.
- `.mcp.json` configures the Blender (3D assets) and Rodin (2D art via GPT Image Flare) MCP servers.

Credentials live outside the repo, in `C:\Users\mifma\Documents\CodeSandbox\`: `PackageCredentials.txt` (NuGet publishing), `testkey.txt` (live LLM tests), `HFToken.txt` (Hugging Face). Read them only when the task needs them, and never copy their contents into the repo.
