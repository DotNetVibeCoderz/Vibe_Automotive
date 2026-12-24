# Automotive.Net.AI.Vision

[All packages](README.md)

## Defect

`record` in `Automotive.Net.AI.Vision`

| Member | Description |
|---|---|
| `new Defect(DefectKind Kind, int X, int Y, int Width, int Height, int AreaPixels, double Score)` |  |
| `DefectKind Kind` |  |
| `int X` |  |
| `int Y` |  |
| `int Width` |  |
| `int Height` |  |
| `int AreaPixels` |  |
| `double Score` | Contrast against the local background, in noise standard deviations. |

## DefectKind

`enum` in `Automotive.Net.AI.Vision`

Values: `Scratch`, `Pit`, `Stain`

## DetectionScore

`record` in `Automotive.Net.AI.Vision`

Detection quality against known defects.

| Member | Description |
|---|---|
| `new DetectionScore(int TruePositives, int FalsePositives, int Missed)` | Detection quality against known defects. |
| `int TruePositives` |  |
| `int FalsePositives` |  |
| `int Missed` |  |
| `double Precision` |  |
| `double Recall` |  |
| `DetectionScore Compare(IReadOnlyList<Defect> detected, IReadOnlyList<Defect> actual)` | A detection counts when its box overlaps a known defect of any kind. |

## GrayImage

`class` in `Automotive.Net.AI.Vision`

8-bit greyscale image, row by row.

| Member | Description |
|---|---|
| `new GrayImage(int width, int height, byte[] pixels = default)` |  |
| `int Width` |  |
| `int Height` |  |
| `byte[] Pixels` |  |
| `byte this[int x, int y]` |  |
| `void WritePgm(Stream stream)` | Binary PGM, readable by most image tools. |

## IDefectDetector

`interface` in `Automotive.Net.AI.Vision`

Finds defects in a surface image. Implement it with an ONNX or MediaPipe model for learned detection.

| Member | Description |
|---|---|
| `string Name` |  |
| `IReadOnlyList<Defect> Detect(GrayImage image)` |  |

## SurfaceInspector

`class` in `Automotive.Net.AI.Vision`

Defect detector without a trained model: subtracts the smooth background, thresholds by the image's own noise level, groups pixels and classifies each group by shape. Suits painted or machined surfaces under even light.

| Member | Description |
|---|---|
| `new SurfaceInspector(double threshold = 4.5, int minimumArea = 12, int backgroundRadius = 24)` | Defect detector without a trained model: subtracts the smooth background, thresholds by the image's own noise level, groups pixels and classifies each group by shape. Suits painted or machined surfaces under even light. |
| `string Name` |  |
| `IReadOnlyList<Defect> Detect(GrayImage image)` |  |

## SyntheticPanel

`static class` in `Automotive.Net.AI.Vision`

Painted-panel images with known defects, for tests and demonstrations without a camera.

| Member | Description |
|---|---|
| `ValueTuple<GrayImage, IReadOnlyList<Defect>> Create(int width = 480, int height = 320, int defects = 5, double noise = 2.5, int seed = 1)` |  |
