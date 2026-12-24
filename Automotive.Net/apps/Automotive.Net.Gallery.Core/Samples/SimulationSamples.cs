using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;
using static Automotive.Net.Gallery.Samples.Shared;

namespace Automotive.Net.Gallery.Samples;

internal static class SimulationSamples
{
    private static readonly ChoiceParameter FourWheels = ChoiceParameter.Vehicle(v => !v.IsTwoWheeler, VehicleCatalog.Sedan.Id);

    public static IEnumerable<GallerySample> All =>
    [
        new("lane-change", Workspace.Simulation, L("Double lane change", "Pindah lajur ganda"),
            L("A driver model steers around cones. Raise the speed or lower the grip until the car leaves its lane.", "Model pengemudi menghindari kerucut. Naikkan kecepatan atau kurangi cengkeraman hingga mobil keluar lajur."),
            [FourWheels, new NumberParameter("speed", L("Speed", "Kecepatan"), 30, 130, 5, 80, "km/h"), new NumberParameter("grip", L("Road grip", "Cengkeraman jalan"), 0.2, 1, 0.05, 1)], Sync(LaneChange)),
        new("acceleration", Workspace.Simulation, L("Acceleration and braking", "Akselerasi dan pengereman"),
            L("Full throttle to 100 km/h, then an emergency stop.", "Gas penuh hingga 100 km/jam, lalu pengereman darurat."),
            [ChoiceParameter.Vehicle(v => v.Id != VehicleCatalog.ElectricScooter.Id), new NumberParameter("payload", L("Payload", "Muatan"), 0, 600, 25, 75, "kg"), new NumberParameter("grip", L("Road grip", "Cengkeraman jalan"), 0.2, 1, 0.05, 1)], Sync(Accelerate)),
        new("drive-cycle", Workspace.Simulation, L("Energy use in a drive cycle", "Pemakaian energi dalam siklus berkendara"),
            L("Fuel or electricity use when the vehicle follows a standard speed trace.", "Konsumsi bahan bakar atau listrik saat kendaraan mengikuti pola kecepatan standar."),
            [ChoiceParameter.Vehicle(v => v.Id != VehicleCatalog.ElectricScooter.Id), new ChoiceParameter("cycle", L("Drive cycle", "Siklus berkendara"), [("Urban", L("Urban", "Perkotaan")), ("ExtraUrban", L("Extra-urban", "Luar kota")), ("Nedc", L("NEDC, combined", "NEDC, gabungan"))], "Urban", v => $"DriveCycles.{v}"),
             new NumberParameter("payload", L("Payload", "Muatan"), 0, 500, 25, 75, "kg")], Sync(Cycle)),
        new("sweep", Workspace.Simulation, L("Parameter sweep", "Variasi parameter"),
            L("Runs many simulations in parallel to show how one design value changes the result.", "Menjalankan banyak simulasi secara paralel untuk melihat pengaruh satu nilai desain."),
            [ChoiceParameter.Vehicle(v => v.Id != VehicleCatalog.ElectricScooter.Id), new ChoiceParameter("property", L("Change", "Ubah"), [("drag", L("Drag coefficient", "Koefisien hambat")), ("mass", L("Curb mass", "Massa kosong")), ("tyres", L("Rolling resistance", "Hambatan gelinding"))], "mass"),
             new NumberParameter("range", L("Range", "Rentang"), 5, 40, 5, 20, "%")], Sync(Sweep)),
    ];

    private static ChartModel Chart(SampleInput input, SimulationResult run, string signal, string title, string unit, double scale = 1, int slot = 0) =>
        new(title, input.T("Time (s)", "Waktu (s)"), unit, [ChartSeries.From(run.Signals[signal], title, slot, scale)]);

    /// <summary>The metrics of a run, without those that say little about this test.</summary>
    private static IReadOnlyList<OutputMetric> Metrics(SampleInput input, SimulationResult run, params string[] hide) => [.. run.Metrics.Where(m => !hide.Contains(m.Name)).Select(m => new OutputMetric(input.Name(m.Name), m.Value.F(m.Value >= 100 ? "0" : m.Value >= 20 ? "0.0" : "0.00"), m.Unit.Replace("m/s2", "m/s²").Replace("L/100km", "L/100 km")))];

    private static SampleOutput LaneChange(SampleInput input)
    {
        var vehicle = input.Vehicle; double speed = input.Number("speed"), grip = input.Number("grip");
        // <code lane-change>
        VehicleScenario scenario = VehicleScenario.DoubleLaneChange(vehicle, speed, friction: grip);
        SimulationResult run = new SimulationRunner().Run(scenario);

        double error = run[SimulationAnalyzer.MaxPathError]!.Value;   // metres from the ideal path
        bool passed = error < 0.75;
        SceneModel scene = SceneBuilder.Replay(vehicle, run, cones: true);
        // </code>
        var x = run.Signals[SimulationSignals.X]; var y = run.Signals[SimulationSignals.Y];
        double[] px = x.Values.ToArray(), py = y.Values.ToArray();
        return new()
        {
            Scene = scene,
            Metrics = [new(input.T("Result", "Hasil"), passed ? input.T("Stays in lane", "Tetap di lajur") : input.T("Leaves the lane", "Keluar lajur")), .. Metrics(input, run, "Fuel consumption", "CO2", "Energy consumption", "Final SOC", "Average speed", "Peak acceleration", "Peak deceleration", "Distance")],
            Charts =
            [
                new(input.T("Path seen from above", "Lintasan dari atas"), input.T("Distance (m)", "Jarak (m)"), input.T("Lateral position (m)", "Posisi lateral (m)"), [new(input.T("Driven", "Ditempuh"), px, py), new(input.T("Ideal", "Ideal"), px, [.. px.Select(VehicleScenario.LaneChangePath)], Slot: 1)]),
                Chart(input, run, SimulationSignals.LateralAcceleration, input.T("Lateral acceleration", "Percepatan lateral"), "m/s²"),
            ],
        };
    }

    private static SampleOutput Accelerate(SampleInput input)
    {
        var vehicle = input.Vehicle; double payload = input.Number("payload"), grip = input.Number("grip");
        // <code acceleration>
        VehicleScenario scenario = VehicleScenario.AccelerationAndBraking(vehicle, targetKph: 100) with
        {
            PayloadKg = payload,
            Road = new FlatRoad(Friction: grip),
        };
        SimulationResult run = new SimulationRunner().Run(scenario);

        double? zeroToHundred = run[SimulationAnalyzer.ZeroToHundred];
        double? stopping = run[SimulationAnalyzer.BrakingDistance];
        // </code>
        return new()
        {
            Scene = SceneBuilder.Replay(vehicle, run),
            Metrics = zeroToHundred is null ? [new(input.Name("0-100 km/h"), input.T("Not reached", "Tidak tercapai")), .. Metrics(input, run, "Fuel consumption", "CO2", "Energy consumption", "Final SOC", "Average speed")] : Metrics(input, run, "Fuel consumption", "CO2", "Energy consumption", "Final SOC", "Average speed"),
            Charts = [Chart(input, run, SimulationSignals.Speed, input.T("Speed", "Kecepatan"), "km/h"), Chart(input, run, SimulationSignals.Acceleration, input.T("Acceleration", "Percepatan"), "m/s²")],
        };
    }

    private static SampleOutput Cycle(SampleInput input)
    {
        var vehicle = input.Vehicle; double payload = input.Number("payload");
        var cycle = input["cycle"] switch { "ExtraUrban" => DriveCycles.ExtraUrban, "Nedc" => DriveCycles.Nedc, _ => DriveCycles.Urban };
        // <code drive-cycle>
        VehicleScenario scenario = VehicleScenario.FollowCycle(vehicle, cycle, payload);
        SimulationResult run = new SimulationRunner().Run(scenario);

        foreach (Metric metric in run.Metrics)
            Console.WriteLine($"{metric.Name}: {metric.Value:0.00} {metric.Unit}");
        // </code>
        bool electric = vehicle.Powertrain != PowertrainKind.Combustion;
        return new()
        {
            Metrics = Metrics(input, run),
            Charts =
            [
                new(input.T("Speed", "Kecepatan"), input.T("Time (s)", "Waktu (s)"), "km/h", [ChartSeries.From(run.Signals[SimulationSignals.Speed], input.T("Vehicle", "Kendaraan")), new(input.T("Target", "Target"), cycle.Time, cycle.SpeedKph, Slot: 1)]),
                Chart(input, run, SimulationSignals.TractivePower, input.T("Power at the wheels", "Daya di roda"), "kW", run.Signals[SimulationSignals.TractivePower].Definition.Unit == "W" ? 0.001 : 1),
                .. electric ? [Chart(input, run, SimulationSignals.Soc, input.T("State of charge", "State of charge"), run.Signals[SimulationSignals.Soc].Definition.Unit)] : Array.Empty<ChartModel>(),
            ],
        };
    }

    private static SampleOutput Sweep(SampleInput input)
    {
        var vehicle = input.Vehicle; string property = input["property"]; double range = input.Number("range");
        // <code sweep>
        VehicleDefinition Variant(double factor) => property switch
        {
            "drag" => vehicle with { Aero = vehicle.Aero with { DragCoefficient = vehicle.Aero.DragCoefficient * factor } },
            "tyres" => vehicle with { Tires = vehicle.Tires with { RollingResistance = vehicle.Tires.RollingResistance * factor } },
            _ => vehicle with { Mass = vehicle.Mass with { Curb = vehicle.Mass.Curb * factor, MaxGross = vehicle.Mass.MaxGross * factor } },
        };
        double[] factors = [.. Enumerable.Range(0, 9).Select(i => 1 + range / 100 * (i - 4) / 4)];
        IReadOnlyList<SweepPoint> points = SimulationBatch.Sweep(factors, f => VehicleScenario.FollowCycle(Variant(f), DriveCycles.Nedc));

        string metric = vehicle.Powertrain == PowertrainKind.BatteryElectric ? SimulationAnalyzer.EnergyConsumption : SimulationAnalyzer.FuelConsumption;
        double[] consumption = [.. points.Select(p => p.Result[metric] ?? double.NaN)];
        double sensitivity = (consumption[^1] / consumption[0] - 1) / (factors[^1] / factors[0] - 1); // % per %
        // </code>
        string unit = points[0].Result.Metrics.First(m => m.Name == metric).Unit;
        double[] percent = [.. factors.Select(f => (f - 1) * 100)];
        return new()
        {
            Metrics = [new(input.T("Effect of a 10% increase", "Dampak kenaikan 10%"), (sensitivity * 10).F("+0.0;-0.0"), "%"), new(input.T("Today", "Saat ini"), consumption[4].F("0.00"), unit), new(input.T("Simulations", "Simulasi"), $"{points.Count}")],
            Charts = [new(input.Name(metric), input.T("Change (%)", "Perubahan (%)"), unit, [new(input.Name(metric), percent, consumption)]) { References = [new(input.T("Current design", "Desain saat ini"), 0, true)] }],
        };
    }
}
