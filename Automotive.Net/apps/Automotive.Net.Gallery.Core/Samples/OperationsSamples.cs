using System.Numerics;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Manufacturing;
using Automotive.Net.Manufacturing.MES;
using Automotive.Net.Manufacturing.Quality;
using Automotive.Net.Manufacturing.Robotics;
using Automotive.Net.Signals;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;
using static Automotive.Net.Gallery.Samples.Shared;

namespace Automotive.Net.Gallery.Samples;

internal static class OperationsSamples
{
    internal static readonly ChoiceParameter Fault = ChoiceParameter.Of("fault", L("Fault in the virtual vehicle", "Gangguan pada kendaraan virtual"), VirtualFault.CylinderOneMisfire,
        (VirtualFault.None, L("None", "Tidak ada")), (VirtualFault.CylinderOneMisfire, L("Misfire in cylinder 1", "Misfire di silinder 1")), (VirtualFault.Overheating, L("Overheating", "Mesin terlalu panas")),
        (VirtualFault.WeakAlternator, L("Weak alternator", "Alternator lemah")), (VirtualFault.VacuumLeak, L("Vacuum leak", "Kebocoran vakum")), (VirtualFault.CatalystAging, L("Aged catalyst", "Katalis menua")), (VirtualFault.WheelSpeedSensor, L("Wheel speed sensor", "Sensor kecepatan roda")));

    public static IEnumerable<GallerySample> All =>
    [
        new("ecu-scan", Workspace.Diagnostics, L("Scan a vehicle", "Pindai kendaraan"),
            L("Reads trouble codes and live data from a virtual ECU, scores the health and suggests repairs.", "Membaca kode masalah dan data langsung dari ECU virtual, menilai kesehatan, dan menyarankan perbaikan."),
            [Fault], Scan),
        new("can-decode", Workspace.Diagnostics, L("Decode CAN frames", "Dekode frame CAN"),
            L("Encodes a signal with a DBC database, shows the bytes on the bus and reads them back.", "Mengodekan sinyal dengan basis data DBC, menampilkan byte di bus, lalu membacanya kembali."),
            [new NumberParameter("rpm", L("Engine speed", "Putaran mesin"), 0, 7000, 50, 2350, "rpm"), new NumberParameter("torque", L("Torque", "Torsi"), -50, 250, 1, 84, "Nm"), new NumberParameter("coolant", L("Coolant", "Pendingin"), -40, 130, 1, 91, "°C")], Sync(Can)),
        new("safety-modes", Workspace.Diagnostics, L("Operating modes and audit", "Mode operasi dan audit"),
            L("Shows what each mode allows on a vehicle, and records every decision in a tamper-evident log.", "Menunjukkan apa yang diizinkan tiap mode pada kendaraan, dan mencatat setiap keputusan dalam log yang tahan manipulasi."),
            [ChoiceParameter.Of("mode", L("Mode", "Mode"), OperationMode.ReadOnlyDiagnostics, (OperationMode.Simulation, L("Simulation", "Simulasi")), (OperationMode.ReadOnlyDiagnostics, L("Read-only diagnostics", "Diagnostik hanya baca")), (OperationMode.AuthorizedEngineering, L("Authorised engineering", "Rekayasa berizin")), (OperationMode.Production, L("Production", "Produksi")))], Sync(Modes)),

        new("line-balancing", Workspace.Manufacturing, L("Balance an assembly line", "Seimbangkan lini perakitan"),
            L("Assigns tasks to stations so that none exceeds the takt time.", "Membagi tugas ke stasiun sehingga tidak ada yang melebihi takt time."),
            [new NumberParameter("demand", L("Vehicles per shift", "Kendaraan per shift"), 60, 280, 10, 240), ChoiceParameter.Vehicle(v => !v.IsTwoWheeler, VehicleCatalog.HybridSuv.Id)], Sync(Line)),
        new("schedule", Workspace.Manufacturing, L("Schedule production orders", "Jadwalkan order produksi"),
            L("Plans orders over shared machines and reports late orders and machine use.", "Merencanakan order pada mesin bersama serta melaporkan keterlambatan dan pemakaian mesin."),
            [new NumberParameter("orders", L("Number of orders", "Jumlah order"), 3, 14, 1, 8), new NumberParameter("presses", L("Presses", "Mesin pres"), 1, 3, 1, 1)], Sync(Scheduling)),
        new("spc", Workspace.Manufacturing, L("Control chart and capability", "Peta kendali dan kapabilitas"),
            L("Detects a drifting process before parts leave tolerance.", "Mendeteksi proses yang bergeser sebelum komponen keluar toleransi."),
            [new NumberParameter("shift", L("Process shift after sample 20", "Pergeseran proses setelah sampel 20"), 0, 0.2, 0.01, 0.08, "mm"), new NumberParameter("spread", L("Process spread", "Sebaran proses"), 0.02, 0.15, 0.01, 0.06, "mm")], Sync(ControlChart)),
        new("traceability", Workspace.Manufacturing, L("Trace a component lot", "Lacak lot komponen"),
            L("Records each step and lot during assembly, then finds every vehicle affected by a bad lot.", "Mencatat setiap langkah dan lot saat perakitan, lalu mencari semua kendaraan yang terdampak lot bermasalah."),
            [new NumberParameter("units", L("Units built", "Unit dirakit"), 4, 40, 1, 16), new NumberParameter("lotSize", L("Lot size", "Ukuran lot"), 2, 12, 1, 5)], Trace),

        new("weld-cell", Workspace.Robotics, L("Spot weld cell", "Sel las titik"),
            L("Orders the welds, solves the joint angles and plans a path within the limits of the robot.", "Mengurutkan titik las, menghitung sudut sendi, dan merencanakan lintasan dalam batas robot."),
            [new NumberParameter("welds", L("Spot welds", "Titik las"), 3, 16, 1, 8), new NumberParameter("distance", L("Distance to the panel", "Jarak ke panel"), 1.1, 2.6, 0.1, 1.5, "m")], Sync(Weld)),
        new("robot-reach", Workspace.Robotics, L("Robot reach", "Jangkauan robot"),
            L("Checks where the robot can hold its tool pointing down at a given height.", "Memeriksa posisi yang dapat dijangkau robot dengan alat mengarah ke bawah pada ketinggian tertentu."),
            [new NumberParameter("height", L("Tool height", "Tinggi alat"), 0.1, 1.8, 0.1, 0.6, "m")], Sync(Reach)),
    ];

    private static async Task<SampleOutput> Scan(SampleInput input, CancellationToken cancellationToken)
    {
        var fault = input.Choice<VirtualFault>("fault");
        // <code ecu-scan>
        var ecu = new VirtualVehicle(Vin.Create("MHK", "GR15S", 2026, "J000123")).Inject(fault);
        await using var link = new SimulatedDiagnosticLink(ecu);

        var service = new DiagnosticService();
        DiagnosticSession session = await service.ScanAsync(link, OperationContext.Simulated("technician"), vehicleId: "V-1");

        foreach (ServiceRecommendation advice in session.Recommendations)
            Console.WriteLine($"{advice.Priority}: {advice.Action.En}");
        // </code>
        return new()
        {
            Metrics = [new(input.T("Health score", "Skor kesehatan"), session.HealthScore.F("0"), "/ 100"), new(input.T("Trouble codes", "Kode masalah"), $"{session.Codes.Count}"), new(input.T("Values out of range", "Nilai di luar batas"), $"{session.LiveData.Count(r => !r.IsNormal)}"), new("VIN", session.Vin)],
            Tables =
            [
                new(input.T("Trouble codes", "Kode masalah"), [input.T("Code", "Kode"), input.T("Meaning", "Arti"), input.T("Severity", "Tingkat"), input.T("State", "Status")],
                    [.. session.Codes.Select(c => { var k = service.Knowledge.Describe(c.Code); return (IReadOnlyList<string>)[c.Code.Code, k.Title.Get(input.Language), SeverityName(input, k.Severity), c.State == DtcState.Pending ? input.T("Pending", "Tertunda") : input.T("Confirmed", "Terkonfirmasi")]; })]),
                new(input.T("Recommended work", "Pekerjaan yang disarankan"), [input.T("Priority", "Prioritas"), input.T("Action", "Tindakan"), input.T("Because of", "Berdasarkan")],
                    [.. session.Recommendations.Select(r => (IReadOnlyList<string>)[SeverityName(input, r.Priority), r.Action.Get(input.Language), string.Join(", ", r.Codes)])]),
                new(input.T("Live data", "Data langsung"), [input.T("Value", "Nilai"), input.T("Reading", "Pembacaan"), input.T("Normal range", "Rentang normal"), "Status"],
                    [.. session.LiveData.Select(r => { var (name, unit, min, max) = r.Value.Describe(); return (IReadOnlyList<string>)[name.Get(input.Language), $"{r.Reading.F("0.0")} {unit}", $"{min.F()} - {max.F()}", r.IsNormal ? "OK" : input.T("Out of range", "Di luar batas")]; })]),
            ],
            Note = input.T("Recommendations support a technician. They do not replace an inspection.", "Rekomendasi membantu teknisi dan tidak menggantikan pemeriksaan."),
        };
    }

    internal static string SeverityName(SampleInput input, Severity s) => s switch
    {
        Severity.Info => input.T("Information", "Informasi"), Severity.Low => input.T("Low", "Rendah"), Severity.Medium => input.T("Medium", "Sedang"), Severity.High => input.T("High", "Tinggi"), _ => input.T("Critical", "Kritis"),
    };

    private static SampleOutput Can(SampleInput input)
    {
        double rpm = input.Number("rpm"), torque = input.Number("torque"), coolant = input.Number("coolant");
        // <code can-decode>
        CanMessage message = GraviCan.Database.Message("EngineStatus");
        byte[] frame = message.Encode(new Dictionary<string, double>
        {
            ["EngineSpeed"] = rpm, ["EngineTorque"] = torque, ["CoolantTemp"] = coolant, ["Throttle"] = 22,
        });

        IReadOnlyDictionary<string, double> decoded = message.Decode(frame);
        string onTheBus = $"{message.Id:X3}#{Convert.ToHexString(frame)}";
        // </code>
        return new()
        {
            Metrics = [new(input.T("Frame on the bus", "Frame di bus"), onTheBus), new(input.T("Sender", "Pengirim"), message.Sender), new(input.T("Length", "Panjang"), $"{message.Length}", "byte")],
            Tables = [new(input.T("Signals", "Sinyal"), [input.T("Signal", "Sinyal"), input.T("Value", "Nilai"), input.T("Start bit", "Bit awal"), input.T("Bits", "Jumlah bit"), input.T("Byte order", "Urutan byte"), input.T("Factor", "Faktor"), "Offset"],
                [.. message.Signals.Select(s => (IReadOnlyList<string>)[s.Name, $"{decoded[s.Name].F()} {s.Unit}", $"{s.StartBit}", $"{s.Length}", s.BigEndian ? "Motorola" : "Intel", s.Factor.F("0.####"), s.Offset.F()])])],
        };
    }

    private static SampleOutput Modes(SampleInput input)
    {
        var mode = input.Choice<OperationMode>("mode");
        // <code safety-modes>
        var context = new OperationContext(mode, "engineer-7", AuthorizationId: mode == OperationMode.AuthorizedEngineering ? "ENG-2026-041" : null);
        var audit = new AuditTrail();
        var decisions = new List<(VehicleAction Action, bool Allowed, string Reason)>();

        foreach (VehicleAction action in Enum.GetValues<VehicleAction>())
        {
            bool allowed = DefaultSafetyPolicy.Instance.IsAllowed(context, action, out string reason);
            audit.Append(context, action.ToString(), "vehicle V-1", allowed);
            decisions.Add((action, allowed, reason));
        }
        bool untouched = audit.Verify(); // false when an entry was changed later
        // </code>
        string Name(VehicleAction a) => a switch { VehicleAction.Read => input.T("Read data", "Baca data"), VehicleAction.ClearCodes => input.T("Clear trouble codes", "Hapus kode masalah"), VehicleAction.WriteParameter => input.T("Write a parameter", "Tulis parameter"), _ => input.T("Move an actuator", "Gerakkan aktuator") };
        return new()
        {
            Metrics = [new(input.T("Allowed actions", "Tindakan diizinkan"), $"{decisions.Count(d => d.Allowed)} / {decisions.Count}"), new(input.T("Audit log", "Log audit"), untouched ? input.T("Intact", "Utuh") : input.T("Changed", "Berubah"))],
            Tables =
            [
                new(input.T("Decisions", "Keputusan"), [input.T("Action", "Tindakan"), input.T("Decision", "Keputusan"), input.T("Reason", "Alasan")], [.. decisions.Select(d => (IReadOnlyList<string>)[Name(d.Action), d.Allowed ? input.T("Allowed", "Diizinkan") : input.T("Refused", "Ditolak"), d.Reason is "" ? "-" : d.Reason])]),
                new(input.T("Audit entries", "Entri audit"), [input.T("No.", "No."), input.T("Actor", "Pelaku"), input.T("Action", "Tindakan"), "Hash"], [.. audit.Entries.Select(e => (IReadOnlyList<string>)[$"{e.Sequence}", e.Actor, e.Action, e.Hash[..16] + "…"])]),
            ],
        };
    }

    private static SampleOutput Line(SampleInput input)
    {
        int demand = input.Integer("demand"); var vehicle = input.Vehicle;
        // <code line-balancing>
        AssemblyTask[] tasks =
        [
            new("body", "Mount body on carrier", 55), new("harness", "Lay wiring harness", 70, "body"), new("dash", "Fit dashboard", 62, "harness"),
            new("carpet", "Fit carpet", 40, "harness"), new("suspension", "Mount suspension", 80, "body"), new("drive", "Mount powertrain", 95, "suspension"),
            new("brakes", "Connect brake lines", 45, "suspension"), new("glass", "Bond windscreen", 58, "dash"), new("seats", "Fit seats", 50, "carpet"),
            new("wheels", "Fit wheels", 42, "brakes", "drive"), new("fluids", "Fill fluids", 48, "drive", "brakes"), new("doors", "Hang doors", 66, "seats", "glass"),
            new("bumper", "Fit bumpers", 44, "drive"), new("test", "End-of-line test", 60, "wheels", "fluids", "doors", "bumper"),
        ];
        double takt = LineBalancer.Takt(availableMinutes: 450, demand);
        LineBalance line = LineBalancer.Balance(tasks, takt);

        SceneModel scene = SceneBuilder.AssemblyLine(vehicle, [.. line.Stations.Select(s => s.Seconds)], takt);
        // </code>
        return new()
        {
            Scene = scene,
            Metrics = [new(input.T("Stations", "Stasiun"), $"{line.Stations.Count}"), new(input.T("Takt time", "Takt time"), takt.F("0.0"), "s"), new(input.T("Line efficiency", "Efisiensi lini"), (line.Efficiency * 100).F("0"), "%"), new(input.T("Slowest station", "Stasiun terlambat"), line.BottleneckSeconds.F("0"), "s")],
            Charts = [new(input.T("Work per station", "Beban kerja tiap stasiun"), input.T("Station", "Stasiun"), input.T("Seconds", "Detik"), [new(input.T("Work", "Pekerjaan"), Enumerable.Range(0, line.Stations.Count).Select(i => (double)i).ToArray(), [.. line.Stations.Select(s => s.Seconds)], SeriesKind.Bar)]) { Categories = [.. line.Stations.Select(s => $"{s.Number}")], References = [new("Takt", takt)], FromZero = true }],
            Tables = [new(input.T("Assignment", "Pembagian tugas"), [input.T("Station", "Stasiun"), input.T("Tasks", "Tugas"), input.T("Seconds", "Detik")], [.. line.Stations.Select(s => (IReadOnlyList<string>)[$"{s.Number}", string.Join(", ", s.Tasks.Select(t => t.Name)), s.Seconds.F("0")])])],
        };
    }

    private static SampleOutput Scheduling(SampleInput input)
    {
        int orders = input.Integer("orders"), presses = input.Integer("presses");
        // <code schedule>
        Workstation[] stations = [.. Enumerable.Range(1, presses).Select(i => new Workstation($"P{i}", $"Press {i}", "press")), new("W1", "Weld cell", "weld"), new("C1", "Paint booth", "paint")];
        var routings = new Dictionary<string, Routing>
        {
            ["door"] = new("door", [new(10, "Press", "press", 0.6, 30), new(20, "Weld", "weld", 0.9, 15), new(30, "Paint", "paint", 0.7, 20)]),
            ["hood"] = new("hood", [new(10, "Press", "press", 0.5, 30), new(20, "Weld", "weld", 0.4, 15), new(30, "Paint", "paint", 0.8, 20)]),
            ["bracket"] = new("bracket", [new(10, "Press", "press", 0.2, 20), new(20, "Weld", "weld", 0.3, 10)]),
        };
        string[] products = [.. routings.Keys];
        ProductionOrder[] plan = [.. Enumerable.Range(0, orders).Select(i => new ProductionOrder
        {
            Id = $"PO-{i + 1}", ProductId = products[i % 3], Quantity = 80 + i * 37 % 120, DueMinutes = 300 + i * 90,
        })];

        var scheduler = new ProductionScheduler(stations, routings);
        Schedule schedule = scheduler.Plan(plan);
        // </code>
        return new()
        {
            Metrics = [new(input.T("Finished after", "Selesai setelah"), (schedule.Makespan / 60).F("0.0"), input.T("h", "jam")), new(input.T("Total delay", "Total keterlambatan"), schedule.TotalTardiness.F("0"), input.T("min", "menit")), .. stations.Select(s => new OutputMetric(input.T($"Use of {s.Name}", $"Pemakaian {s.Name}"), (schedule.Utilization(s.Id) * 100).F("0"), "%"))],
            Charts = [new(input.T("Order completion", "Penyelesaian order"), "", input.T("Hours", "Jam"), [new(input.T("Finished", "Selesai"), Range(0, orders - 1, orders), [.. plan.Select(o => schedule.Operations.Where(p => p.OrderId == o.Id).Max(p => p.End) / 60)], SeriesKind.Bar), new(input.T("Due", "Tenggat"), Range(0, orders - 1, orders), [.. plan.Select(o => o.DueMinutes / 60)], SeriesKind.Bar, 1)]) { Categories = [.. plan.Select(o => o.Id)], FromZero = true }],
            Tables = [new(input.T("Plan", "Rencana"), [input.T("Start (min)", "Mulai (menit)"), input.T("End (min)", "Selesai (menit)"), "Order", input.T("Product", "Produk"), input.T("Step", "Langkah"), input.T("Station", "Stasiun")], [.. schedule.Operations.OrderBy(o => o.Start).Select(o => (IReadOnlyList<string>)[o.Start.F("0"), o.End.F("0"), o.OrderId, o.ProductId, o.Step.Name, o.WorkstationId])])],
        };
    }

    private static SampleOutput ControlChart(SampleInput input)
    {
        double shift = input.Number("shift"), spread = input.Number("spread");
        // <code spc>
        var random = new Random(11);
        double Noise() => Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
        List<double[]> samples = [.. Enumerable.Range(0, 35).Select(i => Enumerable.Range(0, 5).Select(_ => 12.0 + (i >= 20 ? shift : 0) + spread * Noise()).ToArray())];

        ControlChart limits = Spc.XbarR(samples[..20]);                    // learn from the first 20
        double[] means = [.. samples.Select(s => s.Average())];
        IReadOnlyList<SpcSignal> signals = Spc.Rules(means, limits.CenterLine, (limits.Upper - limits.CenterLine) / 3);
        Capability capability = Spc.Capability(samples, lowerLimit: 11.7, upperLimit: 12.3);
        // </code>
        double[] x = Range(1, means.Length, means.Length);
        int? first = signals.Where(s => s.Subgroup >= 20).Select(s => (int?)s.Subgroup + 1).FirstOrDefault();
        return new()
        {
            Metrics = [new("Cpk", capability.Cpk.F("0.00")), new("Cp", capability.Cp.F("0.00")), new(input.T("Expected defects", "Perkiraan cacat"), capability.DefectsPerMillion.F("0"), "ppm"), new(input.T("Shift detected", "Pergeseran terdeteksi"), first is null ? input.T("No", "Tidak") : input.T($"At sample {first}", $"Pada sampel {first}"))],
            Charts = [new(input.T("Sample means", "Rata-rata sampel"), input.T("Sample", "Sampel"), "mm", [new(input.T("Mean of 5 parts", "Rata-rata 5 komponen"), x, means), .. signals.Count > 0 ? [new ChartSeries(input.T("Rule broken", "Aturan dilanggar"), [.. signals.Select(s => s.Subgroup + 1.0).Distinct()], [.. signals.Select(s => s.Subgroup).Distinct().Select(i => means[i])], SeriesKind.Scatter, 1)] : Array.Empty<ChartSeries>()]) { References = [new(input.T("Upper limit", "Batas atas"), limits.Upper), new(input.T("Lower limit", "Batas bawah"), limits.Lower)] }],
            Tables = signals.Count is 0 ? [] : [new(input.T("Signals", "Sinyal"), [input.T("Sample", "Sampel"), input.T("Rule", "Aturan")], [.. signals.Take(20).Select(s => (IReadOnlyList<string>)[$"{s.Subgroup + 1}", s.Rule])])],
            Note = input.T("Simulated measurements of a 12 mm bore with a tolerance of ±0.3 mm.", "Data pengukuran simulasi untuk lubang 12 mm dengan toleransi ±0,3 mm."),
        };
    }

    private static async Task<SampleOutput> Trace(SampleInput input, CancellationToken cancellationToken)
    {
        int units = input.Integer("units"), lotSize = input.Integer("lotSize");
        // <code traceability>
        var mes = new ManufacturingExecution();
        mes.Release(new ProductionOrder { Id = "PO-1", ProductId = "gravi-sedan-15", Quantity = units },
            new Routing("gravi-sedan-15", [new(10, "Mount brakes", "chassis", 2), new(20, "Final test", "test", 3)]));

        for (int i = 0; i < units; i++)
        {
            string serial = $"SN-{i + 1:000}";
            mes.StartUnit("PO-1", serial);
            mes.Consume(serial, "brake-caliper", $"LOT-{i / lotSize + 1}");
            await mes.CompleteStepAsync(serial, 10, "S1", "operator-3", passed: i % 9 != 4);
            if (i % 9 == 4) await mes.CompleteStepAsync(serial, 10, "S1", "operator-3"); // repeat after rework
            await mes.CompleteStepAsync(serial, 20, "S2", "operator-5");
        }

        IReadOnlyList<ProductUnit> affected = mes.WhereUsed("LOT-2");
        // </code>
        return new()
        {
            Metrics = [new(input.T("Units to recall for LOT-2", "Unit ditarik untuk LOT-2"), $"{affected.Count}", input.T($"of {units}", $"dari {units}")), new(input.T("First pass yield", "First pass yield"), (mes.FirstPassYield() * 100).F("0"), "%"), new(input.T("Order", "Order"), mes.Order("PO-1").Status == ProductionOrderStatus.Completed ? input.T("Completed", "Selesai") : input.T("In progress", "Berjalan"))],
            Tables = [new(input.T("Affected units", "Unit terdampak"), [input.T("Serial", "Nomor seri"), "Lot", input.T("Steps", "Langkah"), "Status"], [.. affected.Select(u => (IReadOnlyList<string>)[u.Serial, u.Components[0].SerialOrLot, string.Join(", ", u.Steps.Select(s => s.StepName + (s.Passed ? "" : input.T(" (failed)", " (gagal)")))), u.Status == UnitStatus.Completed ? input.T("Completed", "Selesai") : $"{u.Status}"])])],
        };
    }

    private static SampleOutput Weld(SampleInput input)
    {
        int welds = input.Integer("welds"); double distance = input.Number("distance");
        // <code weld-cell>
        RobotArm robot = RobotArm.Industrial;
        SpotWeld[] spots = [.. Enumerable.Range(0, welds).Select(i => new SpotWeld($"W{i + 1}",
            Pose.Down(distance + 0.18 * Math.Sin(i * 2.1), -0.7 + 1.4 * (i * 5 % welds) / Math.Max(1, welds - 1), 0.6)))];

        WeldCycle cycle = WeldPlanner.Plan(robot, spots);
        SceneModel scene = SceneBuilder.RobotCell(robot, cycle, spots);
        // </code>
        double[] t = Range(0, Math.Max(cycle.Trajectory.Duration, 0.1), 400);
        double[][] q = [.. t.Select(cycle.Trajectory.At)];
        return new()
        {
            Scene = scene,
            Metrics = [new(input.T("Cycle time", "Waktu siklus"), cycle.CycleSeconds.F("0.0"), "s"), new(input.T("Welds reached", "Titik terjangkau"), $"{cycle.Sequence.Count} / {welds}"), new(input.T("Weld energy", "Energi las"), cycle.WeldEnergyKj.F("0"), "kJ"), new(input.T("Cells per hour", "Siklus per jam"), (3600 / Math.Max(cycle.CycleSeconds, 1)).F("0"))],
            Charts = [new(input.T("Joint angles", "Sudut sendi"), input.T("Time (s)", "Waktu (s)"), input.T("Angle (°)", "Sudut (°)"), [.. Enumerable.Range(0, 3).Select(j => new ChartSeries(input.T($"Joint {j + 1}", $"Sendi {j + 1}"), t, [.. q.Select(v => v[j] * 180 / Math.PI)], Slot: j))])],
            Tables = [new(input.T("Sequence", "Urutan"), [input.T("Order", "Urutan"), input.T("Weld", "Titik las")], [.. cycle.Sequence.Select((s, i) => (IReadOnlyList<string>)[$"{i + 1}", s])])],
            Note = cycle.Unreachable.Count > 0 ? input.T($"Out of reach: {string.Join(", ", cycle.Unreachable)}. Move the panel closer.", $"Di luar jangkauan: {string.Join(", ", cycle.Unreachable)}. Dekatkan panel.") : input.T("The plan checks joint limits, not collisions. Verify collisions before using a real robot.", "Rencana memeriksa batas sendi, bukan tabrakan. Periksa tabrakan sebelum memakai robot sungguhan."),
        };
    }

    private static SampleOutput Reach(SampleInput input)
    {
        double height = input.Number("height");
        // <code robot-reach>
        RobotArm robot = RobotArm.Industrial;
        List<(double X, double Y)> reachable = [], blocked = [];

        for (double x = -2.8; x <= 2.81; x += 0.35)
        for (double y = -2.8; y <= 2.81; y += 0.35)
        {
            double turn = Math.Atan2(y, x); // start the solver facing the target
            double[]? joints = robot.Inverse(Pose.Down(x, y, height), [turn, -0.35, 0.35, 0, 1.2, 0]);
            (joints is null ? blocked : reachable).Add((x, y));
        }
        // </code>
        double far = reachable.Count is 0 ? 0 : reachable.Max(p => Math.Sqrt(p.X * p.X + p.Y * p.Y));
        return new()
        {
            Metrics = [new(input.T("Reachable points", "Titik terjangkau"), $"{reachable.Count} / {reachable.Count + blocked.Count}"), new(input.T("Farthest point", "Titik terjauh"), far.F("0.00"), "m")],
            Charts = [new(input.T("Seen from above, robot at 0, 0", "Dari atas, robot di 0, 0"), "x (m)", "y (m)", [new(input.T("Reachable", "Terjangkau"), [.. reachable.Select(p => p.X)], [.. reachable.Select(p => p.Y)], SeriesKind.Scatter), new(input.T("Out of reach", "Tidak terjangkau"), [.. blocked.Select(p => p.X)], [.. blocked.Select(p => p.Y)], SeriesKind.Scatter, 1)]) { EqualScale = true }],
        };
    }
}
