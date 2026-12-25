# Automotive.Net.Adapters.GeoPandas

[All packages](README.md)

## RoadNetwork

`class` in `Automotive.Net.Adapters.GeoPandas`

Shortest distances over road lines, for `RoutePlanner`.

| Member | Description |
|---|---|
| `int JunctionCount` |  |
| `RoadNetwork Load(string path, double maxSnapKm = 1)` | Reads roads from GeoJSON, Shapefile, GeoPackage and other files. Lines are connected where their ends meet. |
| `double DistanceKm(GeoPoint from, GeoPoint to)` | Road distance in kilometres, or infinity when there is no route. |
