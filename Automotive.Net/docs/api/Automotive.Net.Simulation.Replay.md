# Automotive.Net.Simulation.Replay

[All packages](README.md)

## ReplayFrame

`struct` in `Automotive.Net.Simulation.Replay`

Vehicle pose at a moment of a replay.

| Member | Description |
|---|---|
| `new ReplayFrame(double Time, double X, double Y, double Heading, double SpeedKph, double Steering)` | Vehicle pose at a moment of a replay. |
| `double Time` |  |
| `double X` |  |
| `double Y` |  |
| `double Heading` |  |
| `double SpeedKph` |  |
| `double Steering` |  |

## ReplayPlayer

`class` in `Automotive.Net.Simulation.Replay`

Plays a recorded run at any speed, forwards or backwards. The caller supplies the clock.

| Member | Description |
|---|---|
| `new ReplayPlayer(SimulationResult result)` | Plays a recorded run at any speed, forwards or backwards. The caller supplies the clock. |
| `double Duration` |  |
| `double Position` |  |
| `double Rate` |  |
| `bool Loop` |  |
| `bool IsAtEnd` |  |
| `void Seek(double seconds)` |  |
| `ReplayFrame Advance(double elapsedSeconds)` | Moves by elapsed wall time and returns the interpolated pose. |
| `ReplayFrame FrameAt(double t)` |  |

## RunFile

`static class` in `Automotive.Net.Simulation.Replay`

Compact binary storage for simulation results (`.amrun`): a small header and Brotli-compressed columns. Values are stored as 32-bit floats and times as 64-bit floats.

| Member | Description |
|---|---|
| `void Save(string path, SimulationResult result)` |  |
| `SimulationResult Load(string path)` |  |
| `void Save(Stream stream, SimulationResult result)` |  |
| `SimulationResult Load(Stream stream)` |  |
