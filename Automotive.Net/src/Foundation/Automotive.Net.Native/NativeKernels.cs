using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Automotive.Net.Native;

/// <summary>One rainflow cycle. <see cref="Count"/> is 1 for a full cycle and 0.5 for a half cycle.</summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct RainflowCycle(double Range, double Mean, double Count);

/// <summary>
/// Compute kernels that run in Rust when the native library is present and in C# otherwise. Results are the same.
/// Set <c>AUTOMOTIVE_NATIVE=0</c> to force the managed versions.
/// </summary>
public static partial class NativeKernels
{
    private const string Library = "automotive_native";
    private const int AbiVersion = 1;

    /// <summary>True when the Rust library is loaded and has the expected ABI.</summary>
    public static bool IsNativeAvailable { get; } = Probe();

    /// <summary>Counts load cycles following ASTM E1049.</summary>
    public static RainflowCycle[] Rainflow(ReadOnlySpan<double> signal) => IsNativeAvailable ? RainflowNative(signal) : RainflowManaged(signal);

    /// <summary>Decodes one signal from consecutive 8-byte CAN payloads.</summary>
    /// <param name="startBit">DBC start bit: least significant bit for little-endian, most significant for big-endian signals.</param>
    public static void DecodeCan(ReadOnlySpan<byte> payloads, Span<double> output, int startBit, int length, bool bigEndian, bool signed, double factor, double offset)
    {
        int msb = (7 - startBit / 8) * 8 + startBit % 8;
        if (startBit is < 0 or > 63 || length < 1 || (bigEndian ? length > msb + 1 : startBit + length > 64))
            throw new ArgumentOutOfRangeException(nameof(length), $"A {length}-bit signal does not fit at bit {startBit}.");
        if (payloads.Length != output.Length * 8) throw new ArgumentException("The payload buffer must hold 8 bytes per output value.");
        if (IsNativeAvailable && output.Length >= 64)
        {
            unsafe
            {
                fixed (byte* p = payloads)
                fixed (double* o = output)
                    _ = amn_can_decode(p, (nuint)output.Length, o, (uint)startBit, (uint)length, bigEndian ? 1 : 0, signed ? 1 : 0, factor, offset);
            }
            return;
        }
        DecodeCanManaged(payloads, output, startBit, length, bigEndian, signed, factor, offset);
    }

    /// <summary>Picks at most <paramref name="points"/> sample indices that keep the visual shape of a curve (LTTB).</summary>
    public static int[] Downsample(ReadOnlySpan<double> x, ReadOnlySpan<double> y, int points)
    {
        if (x.Length != y.Length) throw new ArgumentException("x and y must have the same length.");
        ArgumentOutOfRangeException.ThrowIfLessThan(points, 3);
        var indices = new int[Math.Min(points, x.Length)];
        if (indices.Length == x.Length)
        {
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            return indices;
        }
        if (IsNativeAvailable)
        {
            unsafe
            {
                fixed (double* px = x, py = y)
                fixed (int* o = indices)
                    _ = amn_lttb(px, py, (nuint)x.Length, o, (nuint)indices.Length);
            }
            return indices;
        }
        DownsampleManaged(x, y, indices);
        return indices;
    }

    private static unsafe RainflowCycle[] RainflowNative(ReadOnlySpan<double> signal)
    {
        if (signal.IsEmpty) return [];
        var buffer = ArrayPool<RainflowCycle>.Shared.Rent(signal.Length + 1);
        try
        {
            long n;
            fixed (double* s = signal)
            fixed (RainflowCycle* o = buffer)
                n = amn_rainflow(s, (nuint)signal.Length, (double*)o, (nuint)buffer.Length);
            return n < 0 ? throw new InvalidOperationException($"Rainflow kernel failed ({n}).") : buffer.AsSpan(0, (int)n).ToArray();
        }
        finally { ArrayPool<RainflowCycle>.Shared.Return(buffer); }
    }

    internal static RainflowCycle[] RainflowManaged(ReadOnlySpan<double> signal)
    {
        var stack = new List<double>(64);
        var cycles = new List<RainflowCycle>();
        for (int i = 0; i < signal.Length; i++)
        {
            double x = signal[i];
            if (stack.Count > 0 && stack[^1] == x) continue;
            if (stack.Count > 0)
            {
                int next = i + 1;
                while (next < signal.Length && signal[next] == x) next++;
                if (next < signal.Length && (x - stack[^1]) * (signal[next] - x) > 0) continue;
            }
            stack.Add(x);
            while (stack.Count >= 3)
            {
                double range = Math.Abs(stack[^1] - stack[^2]), previous = Math.Abs(stack[^2] - stack[^3]);
                if (range < previous) break;
                if (stack.Count == 3)
                {
                    cycles.Add(Cycle(stack[0], stack[1], 0.5));
                    stack.RemoveAt(0);
                }
                else
                {
                    cycles.Add(Cycle(stack[^3], stack[^2], 1));
                    stack.RemoveRange(stack.Count - 3, 2);
                }
            }
        }
        for (int i = 1; i < stack.Count; i++) cycles.Add(Cycle(stack[i - 1], stack[i], 0.5));
        return [.. cycles];

        static RainflowCycle Cycle(double a, double b, double count) => new(Math.Abs(a - b), (a + b) / 2, count);
    }

    internal static void DecodeCanManaged(ReadOnlySpan<byte> payloads, Span<double> output, int startBit, int length, bool bigEndian, bool signed, double factor, double offset)
    {
        ulong mask = length == 64 ? ulong.MaxValue : (1UL << length) - 1;
        int shift = bigEndian ? (7 - startBit / 8) * 8 + startBit % 8 + 1 - length : startBit;
        for (int i = 0; i < output.Length; i++)
        {
            var bytes = payloads.Slice(i * 8, 8);
            ulong raw = (bigEndian ? BinaryPrimitives.ReadUInt64BigEndian(bytes) : BinaryPrimitives.ReadUInt64LittleEndian(bytes)) >> shift & mask;
            double number = !signed ? raw : length < 64 && (raw >> (length - 1)) == 1 ? (long)(raw | ~mask) : (long)raw;
            output[i] = number * factor + offset;
        }
    }

    internal static void DownsampleManaged(ReadOnlySpan<double> x, ReadOnlySpan<double> y, Span<int> output)
    {
        int n = x.Length, m = output.Length, a = 0;
        double every = (double)(n - 2) / (m - 2);
        output[0] = 0;
        for (int i = 0; i < m - 2; i++)
        {
            int nextStart = (int)((i + 1) * every) + 1, nextEnd = Math.Min((int)((i + 2) * every) + 1, n);
            double ax = 0, ay = 0;
            for (int j = nextStart; j < nextEnd; j++) { ax += x[j]; ay += y[j]; }
            ax /= nextEnd - nextStart;
            ay /= nextEnd - nextStart;
            int start = (int)(i * every) + 1, chosen = start;
            double best = -1;
            for (int j = start; j < nextStart; j++)
            {
                double area = Math.Abs((x[a] - ax) * (y[j] - y[a]) - (x[a] - x[j]) * (ay - y[a]));
                if (area > best) { best = area; chosen = j; }
            }
            output[i + 1] = chosen;
            a = chosen;
        }
        output[m - 1] = n - 1;
    }

    private static bool Probe()
    {
        if (Environment.GetEnvironmentVariable("AUTOMOTIVE_NATIVE") == "0") return false;
        // NuGet consumers get the right path from deps.json. Project references and copied folders need this lookup.
        NativeLibrary.SetDllImportResolver(typeof(NativeKernels).Assembly, static (name, assembly, path) =>
        {
            if (name != Library) return 0;
            if (NativeLibrary.TryLoad(name, assembly, path, out nint handle)) return handle;
            string folder = Path.Combine(AppContext.BaseDirectory, "runtimes", RuntimeInformation.RuntimeIdentifier, "native");
            string file = OperatingSystem.IsWindows() ? $"{Library}.dll" : OperatingSystem.IsMacOS() ? $"lib{Library}.dylib" : $"lib{Library}.so";
            return NativeLibrary.TryLoad(Path.Combine(folder, file), out handle) ? handle : 0;
        });
        try { return amn_abi_version() == AbiVersion; }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { return false; }
    }

    [LibraryImport(Library)] private static partial int amn_abi_version();
    [LibraryImport(Library)] private static unsafe partial long amn_rainflow(double* signal, nuint n, double* output, nuint capacity);
    [LibraryImport(Library)] private static unsafe partial long amn_can_decode(byte* payloads, nuint count, double* output, uint start, uint length, int bigEndian, int signed, double factor, double offset);
    [LibraryImport(Library)] private static unsafe partial long amn_lttb(double* x, double* y, nuint n, int* output, nuint m);
}
