# Automotive.Net.Design

[All packages](README.md)

## BodySection

`struct` in `Automotive.Net.Design`

A cross-section of the body at one longitudinal station.

| Member | Description |
|---|---|
| `new BodySection(double X, double Bottom, double Top, double HalfWidth, double Round)` | A cross-section of the body at one longitudinal station. |
| `double X` | Station, metres forward of the vehicle centre. |
| `double Bottom` |  |
| `double Top` |  |
| `double HalfWidth` |  |
| `double Round` | Corner roundness: 2 is an ellipse, larger values approach a rectangle. |

## DoubleWishboneGeometry

`record` in `Automotive.Net.Design`

Front-view hardpoints of a double wishbone suspension, metres. Y is lateral (outboard positive), Z is up.

| Member | Description |
|---|---|
| `new DoubleWishboneGeometry(Vector2 UpperInner, Vector2 UpperOuter, Vector2 LowerInner, Vector2 LowerOuter, Vector2 ContactPatch)` | Front-view hardpoints of a double wishbone suspension, metres. Y is lateral (outboard positive), Z is up. |
| `Vector2 UpperInner` |  |
| `Vector2 UpperOuter` |  |
| `Vector2 LowerInner` |  |
| `Vector2 LowerOuter` |  |
| `Vector2 ContactPatch` |  |
| `DoubleWishboneGeometry Default` | A typical passenger-car corner. |

## MeshData

`record` in `Automotive.Net.Design`

An indexed triangle mesh in metres. Y is up, +X points forward and +Z to the right.

| Member | Description |
|---|---|
| `new MeshData(Vector3[] Positions, int[] Indices)` | An indexed triangle mesh in metres. Y is up, +X points forward and +Z to the right. |
| `Vector3[] Positions` |  |
| `int[] Indices` |  |
| `ValueTuple<Vector3, Vector3> Bounds` |  |
| `double Volume()` | Signed volume; positive when a closed mesh is wound outward. |

## SuspensionKinematics

`static class` in `Automotive.Net.Design`

Planar (front-view) kinematics of a double wishbone suspension.

| Member | Description |
|---|---|
| `IReadOnlyList<SuspensionState> Sweep(DoubleWishboneGeometry g, double minTravelMm = -80, double maxTravelMm = 80, int steps = 33)` |  |
| `SuspensionState Solve(DoubleWishboneGeometry g, double travelMm)` | Finds the lower-arm angle that gives the requested contact-patch height, then evaluates the linkage. |

## SuspensionState

`struct` in `Automotive.Net.Design`

Suspension state at one wheel travel position.

| Member | Description |
|---|---|
| `new SuspensionState(double TravelMm, double CamberDeg, double RollCenterHeightMm, double TrackChangeMm)` | Suspension state at one wheel travel position. |
| `double TravelMm` | Wheel travel; bump is positive. |
| `double CamberDeg` | Camber change from the design position; negative leans the wheel top inboard. |
| `double RollCenterHeightMm` | Height of the front-view roll centre above ground. |
| `double TrackChangeMm` | Lateral movement of the contact patch. |

## VehicleBom

`static class` in `Automotive.Net.Design`

Creates a first-estimate engineering BOM from a vehicle definition.

| Member | Description |
|---|---|
| `string RootId` |  |
| `BillOfMaterials Create(VehicleDefinition v)` |  |

## VehicleGeometry

`record` in `Automotive.Net.Design`

Exterior geometry derived from a `VehicleDefinition`.

| Member | Description |
|---|---|
| `new VehicleGeometry(MeshData Body, MeshData Greenhouse, IReadOnlyList<WheelPlacement> Wheels)` | Exterior geometry derived from a `VehicleDefinition`. |
| `MeshData Body` |  |
| `MeshData Greenhouse` |  |
| `IReadOnlyList<WheelPlacement> Wheels` |  |

## VehicleGeometryBuilder

`static class` in `Automotive.Net.Design`

Builds simplified exterior surfaces from the vehicle dimensions. The shapes suit packaging studies, visualisation and collision proxies; they are not class-A surfaces.

| Member | Description |
|---|---|
| `VehicleGeometry Build(VehicleDefinition vehicle)` |  |
| `MeshData Loft(IReadOnlyList<BodySection> sections, int subdivisions = 6)` | Closed loft through superellipse sections, refined with Catmull-Rom interpolation between them. |

## WheelPlacement

`record` in `Automotive.Net.Design`

Where a wheel sits and how large it is.

| Member | Description |
|---|---|
| `new WheelPlacement(Vector3 Center, double Radius, double Width, bool Steered)` | Where a wheel sits and how large it is. |
| `Vector3 Center` |  |
| `double Radius` |  |
| `double Width` |  |
| `bool Steered` |  |
