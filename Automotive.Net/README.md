<img src="assets/icon-512.png" alt="Automotive.Net icon" width="110">

# Automotive.Net

[![NuGet](https://img.shields.io/nuget/v/Gravicode.Automotive.Net)](https://www.nuget.org/packages/Gravicode.Automotive.Net)

A modular .NET 10 framework for vehicle engineering, simulation, diagnostics, manufacturing, AI and automotive business. [Bahasa Indonesia](README.id.md)

Design a vehicle, drive it in a simulation, scan its ECU, open a work order and write the service report, all with the same model and without any hardware.

![Web gallery with a lane-change test](docs/images/web-home.png)

## Start

```powershell
dotnet add package Gravicode.Automotive.Net
```

```csharp
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

var car = VehicleCatalog.Sedan;
var run = new SimulationRunner().Run(VehicleScenario.AccelerationAndBraking(car, 100));
foreach (var m in run.Metrics) Console.WriteLine($"{m.Name}: {m.Value:0.0} {m.Unit}");
```

The packages are on [nuget.org](https://www.nuget.org/packages?q=Gravicode.Automotive.Net):

| Package | Use |
|---|---|
| [Gravicode.Automotive.Net](https://www.nuget.org/packages/Gravicode.Automotive.Net) | All domain modules |
| [Gravicode.Automotive.Net.Adapters.*](https://www.nuget.org/packages?q=Gravicode.Automotive.Net.Adapters) | Connections to other libraries, installed one by one |
| [Gravicode.Automotive.Net.Templates](https://www.nuget.org/packages/Gravicode.Automotive.Net.Templates) | `dotnet new install Gravicode.Automotive.Net.Templates` |
| [Gravicode.Automotive.Net.Cli](https://www.nuget.org/packages/Gravicode.Automotive.Net.Cli) | `dotnet tool install -g Gravicode.Automotive.Net.Cli` |

The CAN adapter `Gravicode.Automotive.Net.Adapters.IoTCom` is a preview, so add `--prerelease`.

Package names start with `Gravicode.`, namespaces with `Automotive.Net`. [Getting started](docs/en/getting-started.md) shows the project templates.

## What is in it

- **Domain modules** in 30 packages without third-party dependencies. `Gravicode.Automotive.Net` brings them all.
- **Adapters** in 16 packages for CAN and UDS, Chrono, CAD, ROS 2, SQLite, 3D, charts, maps, vision, reinforcement learning, sentence models, numerics and Claude.
- **Two galleries** with the same 44 working samples: web (Blazor and Three.js) and desktop (Avalonia and ThreeNet). Every sample shows the code that produced its result.
- **A command line tool**, `automotive`, and four `dotnet new` templates.
- **An operations application** for workshop, factory and fleet, with accounts and data in one SQLite file.
- **Simulators for all hardware**: a virtual vehicle, a virtual CAN bus and a simulated robot link.

| Web | Desktop |
|---|---|
| ![Lane change in the web gallery](docs/images/web-lane-change.png) | ![Spot weld cell in the desktop gallery](docs/images/desktop-weld-cell.png) |
| ![Fast charging in the web gallery](docs/images/web-charging.png) | ![Vehicle model in the desktop gallery](docs/images/desktop-vehicle.png) |
| ![Workshop board of the operations application](docs/images/operations-workshop.png) | ![Fleet page of the operations application](docs/images/operations-fleet.png) |

## Run from source

You need the .NET SDK 10.0.203 or later. Node.js is needed only to change the 3D viewer of the web gallery, and Rust only to rebuild the native kernels.

```powershell
dotnet build Automotive.Net.slnx
dotnet test Automotive.Net.slnx
dotnet run --project apps/Automotive.Net.Gallery.Web        # http://localhost:5210
dotnet run --project apps/Automotive.Net.Gallery.Desktop
dotnet run --project apps/Automotive.Net.Operations         # http://localhost:5220
```

## Documentation

| Topic | |
|---|---|
| [Getting started](docs/en/getting-started.md) | First simulation, scan and work order |
| [Architecture](docs/en/architecture.md) | Layers, rules, performance |
| [Modules and adapters](docs/en/modules.md) | What each package does |
| [Guides](docs/en/guides.md) | Real hardware, safety, AI, storage, plugins |
| [Command line](docs/en/cli.md) | All commands |
| [Migration](docs/en/migration.md) | Versions, design names, breaking changes |
| [Marketing kit](docs/marketing/README.md) | Images, screenshots with captions, announcement texts |
| [API reference](docs/api/README.md) | Public types and members |

[Plan](PLAN.md) | [Progress](Progress.md) | [Changelog](CHANGELOG.md) | [Contributing](CONTRIBUTING.md) | [Security](SECURITY.md)

## Limits

Reference vehicles, parts and prices are invented. Results support engineering work and are not a certification to any standard. AI output is a recommendation that a qualified person must confirm.

MIT licence.

---

Created by Gravicode Studios, led by Kang Fadhil.
