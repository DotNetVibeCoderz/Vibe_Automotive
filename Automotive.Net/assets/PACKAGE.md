# Automotive.Net

Modular .NET 10 framework for vehicle engineering, simulation, diagnostics, manufacturing, AI and automotive business.

```powershell
dotnet add package Gravicode.Automotive.Net
```

```csharp
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

var car = VehicleCatalog.All[0];
var run = new SimulationRunner().Run(VehicleScenario.AccelerationAndBraking(car, 100));
foreach (var m in run.Metrics) Console.WriteLine($"{m.Name}: {m.Value:0.0} {m.Unit}");
```

`Gravicode.Automotive.Net` contains all domain modules and has no third-party dependencies. Every module is also available as its own package. Packages named `Gravicode.Automotive.Net.Adapters.*` connect other libraries: CAN and UDS, CAD, SQLite, ROS 2, charts, 3D, maps, vision, reinforcement learning, sentence models and Claude.

Start a project with `dotnet new install Gravicode.Automotive.Net.Templates`, or try `dotnet tool install -g Gravicode.Automotive.Net.Cli`.

Results support engineering work. They are not a certification, and AI output is a recommendation.

Created by Gravicode Studios, led by Kang Fadhil. Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
