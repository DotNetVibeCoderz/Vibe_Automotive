# Automotive.Net.Native

[All packages](README.md)

## NativeKernels

`static class` in `Automotive.Net.Native`

Compute kernels that run in Rust when the native library is present and in C# otherwise. Results are the same. Set `AUTOMOTIVE_NATIVE=0` to force the managed versions.

| Member | Description |
|---|---|
| `bool IsNativeAvailable` | True when the Rust library is loaded and has the expected ABI. |
| `RainflowCycle[] Rainflow(ReadOnlySpan<double> signal)` | Counts load cycles following ASTM E1049. |
| `void DecodeCan(ReadOnlySpan<byte> payloads, Span<double> output, int startBit, int length, bool bigEndian, bool signed, double factor, double offset)` | Decodes one signal from consecutive 8-byte CAN payloads. |
| `int[] Downsample(ReadOnlySpan<double> x, ReadOnlySpan<double> y, int points)` | Picks at most `points` sample indices that keep the visual shape of a curve (LTTB). |

## RainflowCycle

`struct` in `Automotive.Net.Native`

One rainflow cycle. `Count` is 1 for a full cycle and 0.5 for a half cycle.

| Member | Description |
|---|---|
| `new RainflowCycle(double Range, double Mean, double Count)` | One rainflow cycle. `Count` is 1 for a full cycle and 0.5 for a half cycle. |
| `double Range` |  |
| `double Mean` |  |
| `double Count` |  |
