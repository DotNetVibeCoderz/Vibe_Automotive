# Modules and adapters

`Automotive.Net` references every module in this table. You can also install them one by one.

| Package | Layer | Content |
|---|---|---|
| `Automotive.Net.Units` | Foundation | Allocation-free quantities with conversion, parsing and JSON |
| `Automotive.Net.Abstractions` | Foundation | Events, repositories, operation modes, safety policy, audit trail |
| `Automotive.Net.Core` | Foundation | VIN, money, event bus, outbox, validation, serialization |
| `Automotive.Net.Signals` | Foundation | Time series, resampling, statistics, CSV |
| `Automotive.Net.Vehicles` | Foundation | Vehicle definitions, physical vehicles, reference catalogue |
| `Automotive.Net.Components` | Foundation | Components, revisions, bills of materials, materials |
| `Automotive.Net.Native` | Foundation | Rust kernels with managed fallbacks |
| `Automotive.Net.Design` | Engineering | Parametric geometry, suspension kinematics, packaging |
| `Automotive.Net.Mechanics` | Engineering | Stress, beams, fatigue, vibration, ride, heat |
| `Automotive.Net.Engine` | Engineering | Combustion cycles, heat release, performance and fuel maps |
| `Automotive.Net.Powertrain` | Engineering | Gearing, traction, shifting, hybrid energy management |
| `Automotive.Net.EV` | Engineering | Battery packs, SOC and SOH, charging, motors, ageing, range |
| `Automotive.Net.Simulation` | Simulation | Scenarios, drive cycles, runners, metrics, sweeps |
| `Automotive.Net.Simulation.Replay` | Simulation | Compact run files and replay |
| `Automotive.Net.Ecu` | Electronics | CAN signals (DBC), codecs, diagnostic contracts, virtual vehicle |
| `Automotive.Net.Diagnostics` | Electronics | Sessions, trouble code knowledge, health score, reports |
| `Automotive.Net.Telematics` | Electronics | Trips, geofences, driver behaviour, offline buffer |
| `Automotive.Net.Manufacturing` | Manufacturing | Orders, OEE, line balancing, scheduling |
| `Automotive.Net.Manufacturing.MES` | Manufacturing | Shop-floor execution, serial traceability |
| `Automotive.Net.Manufacturing.Quality` | Manufacturing | Process control, capability, inspections, defects |
| `Automotive.Net.Manufacturing.Robotics` | Manufacturing | Arm kinematics, trajectories, welding cells |
| `Automotive.Net.Parts` | Business | Catalogue, supersession, fitment, inventory, procurement |
| `Automotive.Net.Workshop` | Business | Bookings, work orders, estimates, warranty, service reports |
| `Automotive.Net.Dealer` | Business | Stock, quotations, finance, trade-in, sales pipeline |
| `Automotive.Net.Fleet` | Business | Utilisation, maintenance planning, cost, routing |
| `Automotive.Net.AI` | Intelligence | Diagnostic assistant, model clients, predictive maintenance, anomalies |
| `Automotive.Net.AI.Forecasting` | Intelligence | Demand forecasting with backtesting |
| `Automotive.Net.AI.Vision` | Intelligence | Surface inspection pipeline and contracts |
| `Automotive.Net.AI.RL` | Intelligence | Learning environments and safety supervisor |
| `Automotive.Net.Visualization` | Visualization | Charts and 3D scenes without a renderer, SVG output |

## Adapters

| Package | Library | Purpose |
|---|---|---|
| `Automotive.Net.Adapters.IoTCom` | IoTCom.Net | OBD-II and UDS over CAN, virtual ECU on a CAN bus |
| `Automotive.Net.Adapters.Chrono` | Chrono.Net | Multibody vehicle dynamics (Windows x64) |
| `Automotive.Net.Adapters.GravicodeScience` | Gravicode.Science | Filters, spectra, road-load identification |
| `Automotive.Net.Adapters.RLNet` | Gravicode.RLNet | Agent training for the RL environments |
| `Automotive.Net.Adapters.CAD` | Gravicode.CAD | STEP, STL and glTF exchange |
| `Automotive.Net.Adapters.Three` | ThreeNet | 3D rendering of scenes |
| `Automotive.Net.Adapters.Charts` | Gravicode.Matplotlib.Net | PNG, SVG and PDF charts |
| `Automotive.Net.Adapters.ROS2` | ROS2.Net | Robot joint trajectories |
| `Automotive.Net.Adapters.Sqlite` | Microsoft.Data.Sqlite | Offline repositories and outbox |
| `Automotive.Net.Adapters.Anthropic` | Anthropic | Claude for the diagnostic assistant |
| `Automotive.Net.Adapters.Plotly` | Gravicode.Plotly.Net | Interactive HTML charts |
| `Automotive.Net.Adapters.GeoPandas` | GeoPandas.Net | Road-network distances for route planning |
| `Automotive.Net.Adapters.GDAL` | Gravicode.GDAL.Net | Road gradients from elevation maps |
| `Automotive.Net.Adapters.Cesium` | Cesium.Net | Trips, geofences and routes on a 3D globe |
| `Automotive.Net.Adapters.MediaPipe` | Gravicode.MediaPipeNet | Eye tracking for the driver attention monitor |
| `Automotive.Net.Adapters.HFNet` | Gravicode.HFNet | Sentence models for searching repair cases |

`Adapters.IoTCom` is a preview package because IoTCom.Net is one. `Adapters.ROS2` uses the wire format of ROS2.Net 0.1.0; it was tested between two contexts of that library, not with a physical robot.

---

Created by Gravicode Studios, led by Kang Fadhil.
