# Plan

The roadmap follows `solution-design.md` section 17. [Progress.md](Progress.md) records what is done.

| Phase | Goal | State |
|---|---|---|
| 1. Foundation | Units, vehicles, signals, events | Done |
| 2. Diagnostics | Virtual ECU, CAN and UDS adapter, reports | Done with virtual hardware |
| 3. Simulation | Scenarios, replay, Chrono adapter | Done |
| 4. Engineering | Geometry, mechanics, engine, EV, CAD export | First version |
| 5. Manufacturing | MES, quality, robotics, ROS 2 adapter | First version, no physical robot |
| 6. Business | Parts, workshop, dealer, fleet | First version |
| 7. AI | Assistant, forecasting, vision, reinforcement learning | First version |
| 8. Applications | Galleries, command line, templates, docs | Done |
| 9. Hardening | Real hardware, publishing, more platforms | Next |

## Before 1.0

1. Publish the packages to nuget.org.
2. Test diagnostics with a real CAN interface and a stationary vehicle.
3. Build the Rust kernels for Linux and macOS, and test the galleries there.
4. Validate the simulation and battery models against measured data.
5. Get API feedback, then freeze the public API.

## Later

- Adapters for HF.Net and MediaPipeNet (learned vision models), GDAL.Net, GeoPandas.Net and Cesium.Net (maps), and Visual.Net (interactive charts). Routing and inspection work without them today.
- Separate workshop, factory and fleet applications. The desktop gallery covers their views as workspaces.
- CAD import into parametric vehicle definitions.

Created by Gravicode Studios, led by Kang Fadhil. Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
