# Marketing kit

Text and images to announce Automotive.Net 0.2.0. [Bahasa Indonesia](README.id.md)

![A teal sedan that turns into an engineering cutaway with battery and suspension](images/banner-en.jpg)

## Images

| Image | Size | Use | Alternative text |
|---|---|---|---|
| [banner](images/banner-en.jpg) | 1200 x 630 | Link preview, blog header | A teal sedan that turns into an engineering cutaway with battery and suspension |
| [flow](images/flow-en.jpg) | 1600 x 900 | Slides, LinkedIn, X | A design desk, test track, workshop and fleet depot joined by one cable |
| [lane-change](images/lane-change-en.jpg) | 1080 x 1080 | Instagram, Facebook | A car seen from above on an S-shaped path between cones |

![A design desk, test track, workshop and fleet depot joined by one cable](images/flow-en.jpg)

Six portrait slides (1080 x 1350) for Instagram or a LinkedIn document. Post them in this order:

| 1 | 2 | 3 |
|---|---|---|
| ![Slide 1](images/carousel-1-en.jpg) | ![Slide 2](images/carousel-2-en.jpg) | ![Slide 3](images/carousel-3-en.jpg) |
| ![Slide 4](images/carousel-4-en.jpg) | ![Slide 5](images/carousel-5-en.jpg) | ![Slide 6](images/carousel-6-en.jpg) |

The folder [illustrations](illustrations) has the drawings without text, for your own layouts.

## Screenshots and captions

All screenshots show the running applications with simulated data.

![Double lane change](screenshots/lane-change-en.jpg)

**Double lane change.** A driver model steers a sedan around cones at 80 km/h. Largest path error: 0.37 m.

![Fast charging](screenshots/charging-en.jpg)

**Fast charging.** A 100 kW charger fills the e-Hatch 50 from 10 to 80 percent in 31 minutes. Power falls after about half.

![Vehicle scan](screenshots/ecu-scan-en.jpg)

**Vehicle scan.** A virtual car with a misfire reports P0300 and P0301, and the framework suggests the next check.

![Paint inspection](screenshots/surface-inspection-en.jpg)

**Paint inspection.** Finds five of five simulated defects on a generated panel image.

![Spot weld cell](screenshots/weld-cell-en.jpg)

**Spot weld cell.** A simulated robot reaches eight of eight welds in a 14.7 s cycle.

![Workshop board](screenshots/ops-workshop-en.jpg)

**Workshop board.** A repair cannot start while its part is out of stock.

![Battery pack line](screenshots/ops-factory-en.jpg)

**Battery pack line.** Each unit keeps its cell lot, so a lot can be traced later.

![Fleet maintenance](screenshots/ops-fleet-en.jpg)

**Fleet maintenance.** Service dates follow the calendar and the odometer, and go to the workshop with one click.

## Announcement article

### Automotive.Net: one vehicle model, from design to workshop

Automotive software is usually split. The simulation tool has one description of the car, the diagnostic tool has another, and the workshop system knows only a number plate. Automotive.Net is an open-source .NET 10 framework in which these parts share the same vehicle data.

Define a vehicle in C#, drive it through a lane change, inject a misfire and scan it. The scan gives trouble codes and a suggested repair. That becomes a work order with parts, labour and tax, and ends in a service report. Everything runs with a virtual vehicle, so you need no hardware to begin.

```csharp
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

var run = new SimulationRunner().Run(VehicleScenario.AccelerationAndBraking(VehicleCatalog.Sedan, 100));
foreach (var m in run.Metrics) Console.WriteLine($"{m.Name}: {m.Value:0.0} {m.Unit}");
```

The 30 domain packages have no third-party dependencies. Adapters connect them to CAN, CAD, ROS 2, SQLite, maps and language models when you need that. The web and desktop galleries hold 41 samples, and each one shows the code behind its result.

Version 0.2.0 adds road distances for route planning, road slope from elevation maps, trips on a 3D globe, search for similar repairs, and a web application for workshop, factory and fleet.

It is an early version. The simulation has not been compared with measurements of a real car, and diagnostics has been tested with virtual vehicles only. If you have a CAN interface or measured data, your results would help most.

```powershell
dotnet add package Gravicode.Automotive.Net
dotnet new install Gravicode.Automotive.Net.Templates
```

## Posts

**LinkedIn or Facebook** (with the carousel)

> A car model for simulation, another for diagnostics, a third for the workshop. We wanted one.
>
> Automotive.Net is an open-source .NET 10 framework that takes the same vehicle from design to service report. Simulate a lane change, scan a virtual ECU, open the work order, plan the fleet. No hardware needed to start.
>
> 0.2.0 is on NuGet, with 41 samples in English and Indonesian. We are looking for people with a CAN interface or measured vehicle data to test it.
>
> https://github.com/DotNetVibeCoderz/Vibe_Automotive/tree/main/Automotive.Net
>
> #dotnet #csharp #automotive #opensource

**X** (with the lane change image)

> Test a lane change without a test track.
>
> Automotive.Net 0.2.0: open-source .NET 10 packages for vehicle simulation, diagnostics, manufacturing and fleets.
>
> dotnet add package Gravicode.Automotive.Net

**WhatsApp or Telegram**

> Automotive.Net 0.2.0 is out: an open-source .NET 10 framework for vehicle simulation, diagnostics, workshop and fleet. It includes a virtual vehicle, so you can try it without hardware. https://github.com/DotNetVibeCoderz/Vibe_Automotive/tree/main/Automotive.Net

## Facts to use

| Topic | Fact |
|---|---|
| Packages | 49: 30 domain modules, one that brings them all, 16 adapters, the command line tool and the templates |
| Samples | 41, in a web and a desktop gallery, in English and Indonesian |
| Platform | .NET 10. Automated tests run on Windows, Linux and macOS |
| Licence | MIT |
| Credit | Created by Gravicode Studios, led by Kang Fadhil |

## Do not claim

- That it was proven on real vehicles or robots. No hardware test has been done.
- That results replace measurements, a crash test or a certified tool.
- That the attention monitor is a safety system. It was tested with artificial samples and one photo.
- That the operations application is ready for the internet. Version 0.2.0 has no sign-in; later versions need HTTPS in front of them.

The illustrations were made with GPT Image. The headlines were set afterwards in the project font. Say so where a platform asks for a label on generated images.

Created by Gravicode Studios, led by Kang Fadhil.
