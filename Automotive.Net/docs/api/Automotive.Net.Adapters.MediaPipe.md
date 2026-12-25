# Automotive.Net.Adapters.MediaPipe

[All packages](README.md)

## FaceEyeTracker

`class` in `Automotive.Net.Adapters.MediaPipe`

Measures eye closure in camera frames with the MediaPipe face model. Frames are processed locally and not stored.

| Member | Description |
|---|---|
| `EyeSample Read(ReadOnlySpan<byte> rgb, int width, int height, DateTimeOffset time)` |  |
| `EyeSample Read(MPImage image, DateTimeOffset time)` |  |
| `void Dispose()` |  |
