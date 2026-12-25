# Automotive.Net.Adapters.CAD

[All packages](README.md)

## CadExport

`static class` in `Automotive.Net.Adapters.CAD`

Exports vehicle geometry to CAD formats. Automotive.Net is Y-up in metres; CAD files are Z-up in millimetres.

| Member | Description |
|---|---|
| `CadModel ToCad(VehicleDefinition vehicle)` |  |
| `Mesh ToMesh(MeshData mesh)` |  |
| `MeshData Import(string path)` | Reads any format Gravicode.CAD supports back into scene coordinates. |
| `VehicleDefinition FitDefinition(MeshData mesh, VehicleDefinition template, string id)` | Makes a vehicle definition with the outer size of an imported shape. |
