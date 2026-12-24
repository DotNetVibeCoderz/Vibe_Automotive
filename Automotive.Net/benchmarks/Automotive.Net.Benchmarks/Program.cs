using Automotive.Net.Native;
using Automotive.Net.Signals;
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;

BenchmarkSwitcher.FromAssembly(typeof(SimulationBenchmarks).Assembly).Run(args, DefaultConfig.Instance.AddJob(Job.ShortRun.WithToolchain(InProcessEmitToolchain.Instance)));

/// <summary>Whole simulation runs, including signal recording and metrics.</summary>
[MemoryDiagnoser]
public class SimulationBenchmarks
{
    private readonly SimulationRunner _runner = new();
    private readonly VehicleScenario _lane = VehicleScenario.DoubleLaneChange(VehicleCatalog.All[0], 80, 1), _cycle = VehicleScenario.FollowCycle(VehicleCatalog.All[0], DriveCycles.Urban);

    [Benchmark] public object DoubleLaneChange() => _runner.Run(_lane);
    [Benchmark] public object UrbanCycle() => _runner.Run(_cycle);
}

/// <summary>Kernels that have a Rust version. Set AUTOMOTIVE_NATIVE=0 to measure the managed fallback.</summary>
[MemoryDiagnoser]
public class KernelBenchmarks
{
    private readonly double[] _signal = new double[100_000], _x = new double[100_000], _out = new double[100_000];
    private readonly byte[] _frames = new byte[800_000];

    [GlobalSetup]
    public void Setup()
    {
        var random = new Random(1);
        for (int i = 0; i < _signal.Length; i++) { _x[i] = i; _signal[i] = Math.Sin(i * 0.05) * 100 + random.NextDouble() * 20; }
        random.NextBytes(_frames);
    }

    [Benchmark] public int Rainflow() => NativeKernels.Rainflow(_signal).Length;
    [Benchmark] public double DecodeCan() { NativeKernels.DecodeCan(_frames, _out, 7, 16, true, false, 0.25, 0); return _out[^1]; }
    [Benchmark] public int Downsample() => NativeKernels.Downsample(_x, _signal, 1000).Length;
}
