# Migration

0.1.0 is the first version, so there is no older release to migrate from.

## Versions

Until 1.0 a minor version (0.x) may change the API. The changelog lists each breaking change with its replacement. From 1.0 on, only major versions break the API.

## From the names in the design

`solution-design.md` proposes about 100 small packages. They were combined so that an application needs fewer references.

| Design | Now |
|---|---|
| `Automotive.Net.Intelligence.*` | `Gravicode.Automotive.Net.AI`, `AI.Forecasting`, `AI.Vision`, `AI.RL` |
| `Automotive.Net.Simulation.Chrono` | `Gravicode.Automotive.Net.Adapters.Chrono` |
| Other integrations with external libraries | `Gravicode.Automotive.Net.Adapters.*` |
| Sub-packages such as `EV.Battery` or `Workshop.WorkOrders` | Types in the parent package, such as `Gravicode.Automotive.Net.EV` |

## Saved data

JSON writes quantities with their unit. Run files (`.amrun`) start with a format version. Keep the CSV export for data that you archive.

---

Created by Gravicode Studios, led by Kang Fadhil.
