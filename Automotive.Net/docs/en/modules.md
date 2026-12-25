# Modules and adapters

Package names start with `Gravicode.`; namespaces and assemblies do not. The package `Gravicode.Automotive.Net.EV` contains the namespace `Automotive.Net.EV`.

`Gravicode.Automotive.Net` references every module in this table. You can also install them one by one.

| Package | Layer | Content |
|---|---|---|
| `Gravicode.Automotive.Net.Units` | Foundation | Allocation-free quantities with conversion, parsing and JSON |
| `Gravicode.Automotive.Net.Abstractions` | Foundation | Events, repositories, operation modes, safety policy, audit trail |
| `Gravicode.Automotive.Net.Core` | Foundation | VIN, money, event bus, outbox, validation, serialization |
| `Gravicode.Automotive.Net.Signals` | Foundation | Time series, resampling, statistics, CSV |
| `Gravicode.Automotive.Net.Vehicles` | Foundation | Vehicle definitions, physical vehicles, reference catalogue |
| `Gravicode.Automotive.Net.Components` | Foundation | Components, revisions, bills of materials, materials |
| `Gravicode.Automotive.Net.Native` | Foundation | Rust kernels with managed fallbacks |
| `Gravicode.Automotive.Net.Design` | Engineering | Parametric geometry, suspension kinematics, packaging |
| `Gravicode.Automotive.Net.Mechanics` | Engineering | Stress, beams, fatigue, vibration, ride, heat |
| `Gravicode.Automotive.Net.Engine` | Engineering | Combustion cycles, heat release, performance and fuel maps |
| `Gravicode.Automotive.Net.Powertrain` | Engineering | Gearing, traction, shifting, hybrid energy management |
| `Gravicode.Automotive.Net.EV` | Engineering | Battery packs, SOC and SOH, charging, motors, ageing, range |
| `Gravicode.Automotive.Net.Simulation` | Simulation | Scenarios, drive cycles, runners, metrics, sweeps |
| `Gravicode.Automotive.Net.Simulation.Replay` | Simulation | Compact run files and replay |
| `Gravicode.Automotive.Net.Ecu` | Electronics | CAN signals (DBC), codecs, diagnostic contracts, virtual vehicle |
| `Gravicode.Automotive.Net.Diagnostics` | Electronics | Sessions, trouble code knowledge, health score, reports |
| `Gravicode.Automotive.Net.Telematics` | Electronics | Trips, geofences, driver behaviour, offline buffer |
| `Gravicode.Automotive.Net.Manufacturing` | Manufacturing | Orders, OEE, line balancing, scheduling |
| `Gravicode.Automotive.Net.Manufacturing.MES` | Manufacturing | Shop-floor execution, serial traceability |
| `Gravicode.Automotive.Net.Manufacturing.Quality` | Manufacturing | Process control, capability, inspections, defects |
| `Gravicode.Automotive.Net.Manufacturing.Robotics` | Manufacturing | Arm kinematics, trajectories, welding cells |
| `Gravicode.Automotive.Net.Parts` | Business | Catalogue, supersession, fitment, inventory, procurement |
| `Gravicode.Automotive.Net.Workshop` | Business | Bookings, work orders, estimates, warranty, service reports |
| `Gravicode.Automotive.Net.Dealer` | Business | Stock, quotations, finance, trade-in, sales pipeline |
| `Gravicode.Automotive.Net.Fleet` | Business | Utilisation, maintenance planning, cost, routing |
| `Gravicode.Automotive.Net.AI` | Intelligence | Diagnostic assistant, model clients, predictive maintenance, anomalies |
| `Gravicode.Automotive.Net.AI.Forecasting` | Intelligence | Demand forecasting with backtesting |
| `Gravicode.Automotive.Net.AI.Vision` | Intelligence | Surface inspection pipeline and contracts |
| `Gravicode.Automotive.Net.AI.RL` | Intelligence | Learning environments and safety supervisor |
| `Gravicode.Automotive.Net.Visualization` | Visualization | Charts and 3D scenes without a renderer, SVG output |

## Adapters

| Package | Library | Purpose |
|---|---|---|
| `Gravicode.Automotive.Net.Adapters.IoTCom` | IoTCom.Net | OBD-II and UDS over CAN, virtual ECU on a CAN bus |
| `Gravicode.Automotive.Net.Adapters.Chrono` | Chrono.Net | Multibody vehicle dynamics (Windows x64) |
| `Gravicode.Automotive.Net.Adapters.GravicodeScience` | Gravicode.Science | Filters, spectra, road-load identification |
| `Gravicode.Automotive.Net.Adapters.RLNet` | Gravicode.RLNet | Agent training for the RL environments |
| `Gravicode.Automotive.Net.Adapters.CAD` | Gravicode.CAD | STEP, STL and glTF exchange |
| `Gravicode.Automotive.Net.Adapters.Three` | ThreeNet | 3D rendering of scenes |
| `Gravicode.Automotive.Net.Adapters.Charts` | Gravicode.Matplotlib.Net | PNG, SVG and PDF charts |
| `Gravicode.Automotive.Net.Adapters.ROS2` | ROS2.Net | Robot joint trajectories |
| `Gravicode.Automotive.Net.Adapters.Sqlite` | Microsoft.Data.Sqlite | Offline repositories and outbox |
| `Gravicode.Automotive.Net.Adapters.Anthropic` | Anthropic | Claude for the diagnostic assistant |
| `Gravicode.Automotive.Net.Adapters.Plotly` | Gravicode.Plotly.Net | Interactive HTML charts |
| `Gravicode.Automotive.Net.Adapters.GeoPandas` | GeoPandas.Net | Road-network distances for route planning |
| `Gravicode.Automotive.Net.Adapters.GDAL` | Gravicode.GDAL.Net | Road gradients from elevation maps |
| `Gravicode.Automotive.Net.Adapters.Cesium` | Cesium.Net | Trips, geofences and routes on a 3D globe |
| `Gravicode.Automotive.Net.Adapters.MediaPipe` | Gravicode.MediaPipeNet | Eye tracking for the driver attention monitor |
| `Gravicode.Automotive.Net.Adapters.HFNet` | Gravicode.HFNet | Sentence models for searching repair cases |

`Adapters.IoTCom` is a preview package because IoTCom.Net is one. `Adapters.ROS2` uses the wire format of ROS2.Net 0.1.0; it was tested between two contexts of that library, not with a physical robot.

---

Created by Gravicode Studios, led by Kang Fadhil.
