# Changelog

## 0.3.0 (not published yet)

- Route planning follows one-way streets. `RoutePlanner` uses the distance of each direction, and `RoadNetwork` reads the direction from a `oneway` column.
- **Changed:** a road file with a `oneway` column now gives other distances than in 0.2.0, and a stop that cannot be left again is refused.
- Accounts for the operations application, with access per area and a page to manage people.
- Three new gallery samples: routes with one-way streets, tired driver and similar repairs.
- The service report shows its status and hours in the chosen language.
- The name of a limit line at the top of a chart is no longer cut off.

## 0.2.0 (25 December 2026)

- Adapters for Plotly.Net, GeoPandas.Net, GDAL.Net, Cesium.Net, MediaPipe.NET and HF.Net.
- `RoutePlanner.Plan` accepts any distance function.
- `AttentionMonitor` for driver tiredness and `CaseSearch` for similar repairs.
- `CadExport.FitDefinition` starts a vehicle definition from a CAD shape.
- `WorkshopService.NextStatuses` lists the allowed moves of a work order.
- Operations web application for workshop, factory and fleet.

## 0.1.0 (25 December 2026)

- 30 domain packages, the `Gravicode.Automotive.Net` meta package and 10 adapters.
- Web and desktop gallery with 41 samples in English and Indonesian, and a plugin interface.
- `automotive` command line tool and four `dotnet new` templates.
- Rust kernels for Windows x64, Linux x64 and macOS with C# fallbacks.

Created by Gravicode Studios, led by Kang Fadhil. Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
