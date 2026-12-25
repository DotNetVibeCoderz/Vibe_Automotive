# Automotive.Net.Visualization

[All packages](README.md)

## BoxShape

`record` in `Automotive.Net.Visualization`

| Member | Description |
|---|---|
| `new BoxShape(float X, float Y, float Z)` |  |
| `float X` |  |
| `float Y` |  |
| `float Z` |  |

## ChartLayout

`class` in `Automotive.Net.Visualization`

Pixel layout shared by all renderers, so a chart looks the same everywhere.

| Member | Description |
|---|---|
| `new ChartLayout(ChartModel chart, double width, double height)` |  |
| `double Left` |  |
| `double Right` |  |
| `double Top` |  |
| `double Bottom` |  |
| `double X0` |  |
| `double X1` |  |
| `double Y0` |  |
| `double Y1` |  |
| `IReadOnlyList<double> XTicks` |  |
| `IReadOnlyList<double> YTicks` |  |
| `double MapX(double x)` |  |
| `double MapY(double y)` |  |
| `double[] Ticks(double min, double max, int target)` | Round tick values (1, 2 or 5 times a power of ten) that cover the range. |
| `double ReferenceLabelY(double lineY, double plotTop)` | Baseline of the name of a horizontal reference line: above the line, or below it where the plot has no room above. |
| `string Label(double v, IReadOnlyList<double> ticks)` |  |

## ChartModel

`record` in `Automotive.Net.Visualization`

A chart without any renderer attached. The web gallery, the desktop gallery and the SVG writer all draw it.

| Member | Description |
|---|---|
| `new ChartModel(string Title, string XLabel, string YLabel, IReadOnlyList<ChartSeries> Series)` | A chart without any renderer attached. The web gallery, the desktop gallery and the SVG writer all draw it. |
| `string Title` |  |
| `string XLabel` |  |
| `string YLabel` |  |
| `IReadOnlyList<ChartSeries> Series` |  |
| `IReadOnlyList<string> Categories` | Category names for bar charts; series X values are then indices. |
| `IReadOnlyList<ReferenceLine> References` |  |
| `bool EqualScale` | Same scale on both axes, for paths and outlines. |
| `bool FromZero` | Includes zero on the value axis. Bars always do. |
| `ValueTuple<double, double, double, double> Range()` | Data range including bands and reference lines. |

## ChartSeries

`record` in `Automotive.Net.Visualization`

One data series.

| Member | Description |
|---|---|
| `new ChartSeries(string Name, IReadOnlyList<double> X, IReadOnlyList<double> Y, SeriesKind Kind = Line, int Slot = 0, IReadOnlyList<double> Upper = default)` | One data series. |
| `string Name` |  |
| `IReadOnlyList<double> X` |  |
| `IReadOnlyList<double> Y` |  |
| `SeriesKind Kind` |  |
| `int Slot` | Palette slot. Keep it fixed per entity so filtering does not repaint the others. |
| `IReadOnlyList<double> Upper` | Upper edge of a `Band`; `Y` is the lower edge. |
| `ChartSeries From(TimeSeries s, string name, int slot = 0, double scale = 1, int maxPoints = 600)` |  |

## CylinderShape

`record` in `Automotive.Net.Visualization`

Cylinder along the local Y axis.

| Member | Description |
|---|---|
| `new CylinderShape(float RadiusTop, float RadiusBottom, float Height)` | Cylinder along the local Y axis. |
| `float RadiusTop` |  |
| `float RadiusBottom` |  |
| `float Height` |  |

## MeshShape

`record` in `Automotive.Net.Visualization`

| Member | Description |
|---|---|
| `new MeshShape(float[] Positions, int[] Indices)` |  |
| `float[] Positions` |  |
| `int[] Indices` |  |
| `MeshShape From(MeshData mesh)` |  |

## NodeTrack

`class` in `Automotive.Net.Visualization`

Keyframes for a node. Position and rotation arrays are either empty or as long as `Times`.

| Member | Description |
|---|---|
| `new NodeTrack(float[] times, Vector3[] positions, Quaternion[] rotations)` | Keyframes for a node. Position and rotation arrays are either empty or as long as `Times`. |
| `float[] Times` |  |
| `Vector3[] Positions` |  |
| `Quaternion[] Rotations` |  |
| `ValueTuple<Vector3?, Quaternion?> At(float t)` |  |

## PngImage

`static class` in `Automotive.Net.Visualization`

Minimal PNG writer for grey (1 channel), RGB (3) and RGBA (4) images with 8 bits per channel.

| Member | Description |
|---|---|
| `byte[] Encode(ReadOnlySpan<byte> pixels, int width, int height, int channels)` |  |

## ReferenceLine

`record` in `Automotive.Net.Visualization`

A limit, target or average drawn across the plot.

| Member | Description |
|---|---|
| `new ReferenceLine(string Name, double Value, bool Vertical = false)` | A limit, target or average drawn across the plot. |
| `string Name` |  |
| `double Value` |  |
| `bool Vertical` |  |

## SceneBuilder

`static class` in `Automotive.Net.Visualization`

Scenes built from domain objects.

| Member | Description |
|---|---|
| `SceneModel Vehicle(VehicleDefinition vehicle, uint paint = 949382, bool showCenterOfGravity = true)` | The vehicle on a floor, with its centre of gravity marked. |
| `SceneNode VehicleNode(VehicleDefinition vehicle, uint paint, bool showCenterOfGravity = false, NodeTrack track = default, NodeTrack spin = default, NodeTrack steer = default, string name = "vehicle")` | Vehicle node with body, glass and wheels. Origin: ground level at the middle of the vehicle. |
| `SceneNode CenterOfGravityDisc(string name, Vector3 center, float radius, int side)` | The quartered disc that drawings and crash tests use for the centre of gravity. |
| `SceneNode Floor(float radius)` |  |
| `SceneModel Replay(VehicleDefinition vehicle, SimulationResult result, uint paint = 949382, bool cones = false, double frameSeconds = 0.05)` | Plays back a simulation: road, driven path and the moving vehicle. |
| `SceneModel RobotCell(RobotArm arm, WeldCycle cycle, IReadOnlyList<SpotWeld> welds, double frameSeconds = 0.05)` | Robot cell with the arm moving along a trajectory. Robot coordinates (Z up) are converted to scene coordinates. |
| `SceneModel AssemblyLine(VehicleDefinition vehicle, IReadOnlyList<double> stations, double taktSeconds, double playbackSecondsPerTakt = 3)` | Assembly line: one bay per station, with a load column as tall as the station's share of the takt time. |

## SceneCamera

`record` in `Automotive.Net.Visualization`

Where the viewer starts. Angles in degrees; yaw 0 looks along -Z.

| Member | Description |
|---|---|
| `new SceneCamera(Vector3 Target, float Distance, float YawDegrees = 35, float PitchDegrees = 18)` | Where the viewer starts. Angles in degrees; yaw 0 looks along -Z. |
| `Vector3 Target` |  |
| `float Distance` |  |
| `float YawDegrees` |  |
| `float PitchDegrees` |  |
| `string Follow` | Name of the node the camera follows. |

## SceneMaterial

`record` in `Automotive.Net.Visualization`

Physically based surface.

| Member | Description |
|---|---|
| `new SceneMaterial(uint Color, float Metallic = 0, float Roughness = 0.7, float Opacity = 1)` | Physically based surface. |
| `uint Color` | 0xRRGGBB, sRGB. |
| `float Metallic` |  |
| `float Roughness` |  |
| `float Opacity` |  |

## SceneModel

`record` in `Automotive.Net.Visualization`

A 3D scene without a renderer: Y up, metres. Drawn by Three.js on the web and by ThreeNet on the desktop.

| Member | Description |
|---|---|
| `new SceneModel(IReadOnlyList<SceneNode> Nodes, SceneCamera Camera, double Duration = 0)` | A 3D scene without a renderer: Y up, metres. Drawn by Three.js on the web and by ThreeNet on the desktop. |
| `IReadOnlyList<SceneNode> Nodes` |  |
| `SceneCamera Camera` |  |
| `double Duration` |  |
| `IEnumerable<SceneNode> AllNodes` |  |
| `string ToJson()` | JSON for browser viewers: vectors as arrays, colours as numbers, coordinates rounded to 0.1 mm. |

## SceneNode

`class` in `Automotive.Net.Visualization`

An object in a scene. Children move with their parent.

| Member | Description |
|---|---|
| `new SceneNode(string name)` | An object in a scene. Children move with their parent. |
| `string Name` |  |
| `SceneShape Shape` |  |
| `SceneMaterial Material` |  |
| `Vector3 Position` |  |
| `Quaternion Rotation` |  |
| `NodeTrack Track` |  |
| `List<SceneNode> Children` |  |
| `IEnumerable<SceneNode> DescendantsAndSelf()` |  |

## ScenePalette

`static class` in `Automotive.Net.Visualization`

Materials shared by the built-in scenes.

| Member | Description |
|---|---|
| `uint Teal` |  |
| `uint Marker` |  |
| `uint Ink` |  |
| `SceneMaterial Glass` |  |
| `SceneMaterial Rubber` |  |
| `SceneMaterial Alloy` |  |
| `SceneMaterial Asphalt` |  |
| `SceneMaterial Floor` |  |
| `SceneMaterial LaneMark` |  |
| `SceneMaterial Cone` |  |
| `SceneMaterial MarkerYellow` |  |
| `SceneMaterial MarkerBlack` |  |
| `SceneMaterial Paint(uint color)` |  |

## SceneShape

`record` in `Automotive.Net.Visualization`

Geometry of a node, in metres.

## SeriesKind

`enum` in `Automotive.Net.Visualization`

Values: `Line`, `Scatter`, `Bar`, `Band`

## SphereShape

`record` in `Automotive.Net.Visualization`

| Member | Description |
|---|---|
| `new SphereShape(float Radius)` |  |
| `float Radius` |  |

## SvgChart

`static class` in `Automotive.Net.Visualization`

Writes a chart as SVG. Colours are CSS variables (`--am-1` to `--am-4`, `--am-ink`, `--am-muted`, `--am-grid`, `--am-surface`) with light-theme fallbacks, so a page can restyle the chart without rendering it again.

| Member | Description |
|---|---|
| `IReadOnlyList<string> Light` | Series colours for light and dark surfaces, checked for colour-vision deficiency and contrast. |
| `IReadOnlyList<string> Dark` |  |
| `string Render(ChartModel chart, int width = 720, int height = 320)` |  |
| `string Fit(string text, double pixels)` | Shortens a category name to the space it has. |
