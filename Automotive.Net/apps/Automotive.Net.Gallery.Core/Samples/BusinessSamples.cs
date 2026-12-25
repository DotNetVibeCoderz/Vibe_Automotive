using Automotive.Net.Core;
using Automotive.Net.Dealer;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Fleet;
using Automotive.Net.Parts;
using Automotive.Net.Telematics;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;
using Automotive.Net.Workshop;
using static Automotive.Net.Gallery.Samples.Shared;

namespace Automotive.Net.Gallery.Samples;

internal static class BusinessSamples
{
    public static IEnumerable<GallerySample> All =>
    [
        new("routes", Workspace.Fleet, L("Plan delivery routes", "Rencanakan rute pengiriman"),
            L("Groups stops into routes that respect the load limit, then shortens each route.", "Mengelompokkan titik antar menjadi rute sesuai batas muatan, lalu memperpendek setiap rute."),
            [new NumberParameter("stops", L("Stops", "Titik antar"), 5, 40, 1, 20), new NumberParameter("capacity", L("Load limit", "Batas muatan"), 800, 4000, 100, 1500, "kg")], Sync(Routes)),
        new("one-way-streets", Workspace.Fleet, L("Routes with one-way streets", "Rute dengan jalan satu arah"),
            L("Plans a delivery round in a city grid where a share of the streets is open in one direction.", "Merencanakan putaran antar di kota berpetak yang sebagian jalannya hanya satu arah."),
            [new NumberParameter("stops", L("Stops", "Titik antar"), 3, 20, 1, 8), new NumberParameter("oneWay", L("One-way streets", "Jalan satu arah"), 0, 100, 10, 50, "%")], Sync(OneWay)),
        new("maintenance-plan", Workspace.Fleet, L("Maintenance plan", "Rencana perawatan"),
            L("Predicts when each service is due from distance and time.", "Memperkirakan jadwal tiap servis berdasarkan jarak dan waktu."),
            [new NumberParameter("odometer", L("Odometer", "Odometer"), 5000, 150000, 1000, 48000, "km"), new NumberParameter("kmPerDay", L("Distance per day", "Jarak per hari"), 10, 400, 10, 90, "km")], Sync(Maintenance)),
        new("driver-score", Workspace.Fleet, L("Trips and driver score", "Perjalanan dan skor pengemudi"),
            L("Splits telematics data into trips and scores harsh driving, speeding and idling.", "Membagi data telematika menjadi perjalanan, lalu menilai berkendara kasar, ngebut, dan mesin menyala diam."),
            [new NumberParameter("harsh", L("Harsh events", "Kejadian kasar"), 0, 12, 1, 3), new NumberParameter("limit", L("Speed limit", "Batas kecepatan"), 40, 120, 5, 80, "km/h")], Sync(Driver)),

        new("driver-attention", Workspace.Fleet, L("Tired driver", "Pengemudi mengantuk"),
            L("Measures from blinks how much of the last minute the eyes were closed.", "Mengukur dari kedipan berapa bagian dari semenit terakhir mata tertutup."),
            [new NumberParameter("blink", L("Blink length at the end", "Lama kedipan di akhir"), 0.1, 2.5, 0.1, 1, "s"), new NumberParameter("threshold", L("Tired from", "Mengantuk mulai"), 5, 40, 1, 15, "%")], Sync(Attention)),

        new("service-workflow", Workspace.Workshop, L("From fault to service report", "Dari gangguan hingga laporan servis"),
            L("Scans the vehicle, opens a work order, reserves parts, completes the repair and writes the report.", "Memindai kendaraan, membuka perintah kerja, memesan suku cadang, menyelesaikan perbaikan, dan menulis laporan."),
            [OperationsSamples.Fault, new NumberParameter("stock", L("Of each part in stock", "Stok tiap suku cadang"), 0, 5, 1, 2)], Service),
        new("parts-fitment", Workspace.Workshop, L("Find parts that fit", "Cari suku cadang yang cocok"),
            L("Matches parts to a vehicle, follows replacements and calculates when to reorder.", "Mencocokkan suku cadang dengan kendaraan, mengikuti nomor pengganti, dan menghitung waktu pemesanan ulang."),
            [ChoiceParameter.Vehicle(v => v.Make == VehicleCatalog.Sedan.Make), new NumberParameter("demand", L("Demand per day", "Permintaan per hari"), 0.1, 5, 0.1, 0.8), new NumberParameter("leadTime", L("Delivery time", "Waktu pengiriman"), 1, 45, 1, 14)], Sync(Fitment)),

        new("quotation", Workspace.Market, L("Offer with finance", "Penawaran dengan pembiayaan"),
            L("Calculates price, tax, trade-in and monthly payment.", "Menghitung harga, pajak, tukar tambah, dan angsuran bulanan."),
            [new NumberParameter("discount", L("Discount", "Diskon"), 0, 15, 0.5, 3, "%"), new NumberParameter("downPayment", L("Down payment", "Uang muka"), 10, 70, 5, 25, "%"), new NumberParameter("rate", L("Annual interest", "Bunga per tahun"), 2, 18, 0.5, 8, "%"), new NumberParameter("months", L("Months", "Bulan"), 12, 72, 12, 48)], Sync(Quote)),
        new("trade-in", Workspace.Market, L("Trade-in value", "Nilai tukar tambah"),
            L("Estimates the value from age, distance, condition and the diagnostic health score.", "Memperkirakan nilai dari usia, jarak, kondisi, dan skor kesehatan diagnostik."),
            [ChoiceParameter.Vehicle(), new NumberParameter("age", L("Age", "Usia"), 0, 15, 1, 4), new NumberParameter("distance", L("Distance", "Jarak"), 0, 250000, 5000, 60000, "km"),
             ChoiceParameter.Of("condition", L("Condition", "Kondisi"), VehicleCondition.Good, (VehicleCondition.Excellent, L("Excellent", "Sangat baik")), (VehicleCondition.Good, L("Good", "Baik")), (VehicleCondition.Fair, L("Fair", "Cukup")), (VehicleCondition.Poor, L("Poor", "Buruk"))), new NumberParameter("health", L("Health score", "Skor kesehatan"), 0, 100, 5, 90)], Sync(TradeIn)),
        new("sales-pipeline", Workspace.Market, L("Sales pipeline", "Pipeline penjualan"),
            L("Weights open leads by stage and lists customers who need a call.", "Memberi bobot pada prospek menurut tahap dan menampilkan pelanggan yang perlu dihubungi."),
            [new NumberParameter("leads", L("Open leads", "Prospek"), 5, 60, 5, 30), new NumberParameter("days", L("Call after days without contact", "Hubungi setelah hari tanpa kontak"), 2, 21, 1, 7)], Sync(Pipeline)),
    ];

    private static SampleOutput Routes(SampleInput input)
    {
        int stops = input.Integer("stops"); double capacity = input.Number("capacity");
        // <code routes>
        var depot = new GeoPoint(-6.200, 106.816); // Jakarta
        var random = new Random(4);
        Stop[] deliveries = [.. Enumerable.Range(1, stops).Select(i => new Stop($"S{i}",
            new GeoPoint(depot.Latitude + (random.NextDouble() - 0.5) * 0.24, depot.Longitude + (random.NextDouble() - 0.5) * 0.24), DemandKg: 100 + random.Next(300)))];

        RoutePlan plan = RoutePlanner.Plan(depot, deliveries, capacity);
        // </code>
        double single = deliveries.Sum(s => 2 * 1.3 * depot.DistanceKm(s.Position));
        double X(GeoPoint p) => (p.Longitude - depot.Longitude) * 111.32 * Math.Cos(depot.Latitude * Math.PI / 180);
        double Y(GeoPoint p) => (p.Latitude - depot.Latitude) * 110.57;
        // With more than four routes the colours stop identifying them, so every route shares one colour.
        bool distinct = plan.Routes.Count <= 4;
        double[] Path(Func<GeoPoint, double> f, VehicleRoute r) => [0, .. r.Stops.Select(s => f(s.Position)), 0];
        ChartSeries[] lines = distinct ? [.. plan.Routes.Select((r, i) => new ChartSeries(input.T($"Route {i + 1}", $"Rute {i + 1}"), Path(X, r), Path(Y, r), Slot: i))]
            : [new ChartSeries(input.T("Routes", "Rute"), [.. plan.Routes.SelectMany(r => Path(X, r))], [.. plan.Routes.SelectMany(r => Path(Y, r))])];
        return new()
        {
            Metrics = [new(input.T("Total distance", "Jarak total"), plan.TotalKm.F("0"), "km"), new(input.T("Routes", "Rute"), $"{plan.Routes.Count}"), new(input.T("Saved against single trips", "Hemat dibanding antar satu per satu"), (100 * (1 - plan.TotalKm / single)).F("0"), "%"), new(input.T("Mean load", "Muatan rata-rata"), (100 * plan.Routes.Average(r => r.LoadKg) / capacity).F("0"), "%")],
            Charts = [new(input.T("Routes from the depot at 0, 0", "Rute dari depo di 0, 0"), input.T("East (km)", "Timur (km)"), input.T("North (km)", "Utara (km)"), lines) { EqualScale = true }],
            Tables = [new(input.T("Routes", "Rute"), [input.T("Route", "Rute"), input.T("Stops", "Titik antar"), input.T("Load (kg)", "Muatan (kg)"), input.T("Distance (km)", "Jarak (km)")], [.. plan.Routes.Select((r, i) => (IReadOnlyList<string>)[$"{i + 1}", string.Join(", ", r.Stops.Select(s => s.Id)), r.LoadKg.F("0"), r.DistanceKm.F("0.0")])])],
            Note = input.T("Distances use a straight line times 1.3. Connect a road network for exact times.", "Jarak memakai garis lurus dikali 1,3. Hubungkan jaringan jalan untuk waktu yang tepat."),
        };
    }

    private static SampleOutput Maintenance(SampleInput input)
    {
        double odometer = input.Number("odometer"), kmPerDay = input.Number("kmPerDay");
        // <code maintenance-plan>
        var today = new DateOnly(2026, 6, 1);
        var vehicle = new VehicleInstance
        {
            Id = "TRUCK-7", DefinitionId = "gravi-truck-8t", Vin = Vin.Create("MHK", "GT80D", 2025, "T000707"), OdometerKm = odometer, BuiltOn = new(2025, 1, 15),
        };
        MaintenanceState[] lastDone = [.. MaintenancePlanner.StandardTasks.Select(t =>
            new MaintenanceState(vehicle.Id, t.Name, LastKm: Math.Floor(odometer / t.EveryKm) * t.EveryKm, LastDate: new(2025, 11, 1)))];

        IReadOnlyList<MaintenanceForecast> plan = MaintenancePlanner.Plan(vehicle, kmPerDay, MaintenancePlanner.StandardTasks, lastDone, today);
        // </code>
        var next = plan.OrderBy(p => p.DaysLeft).ToList();
        decimal quarter = next.Where(p => p.DaysLeft <= 90).Sum(p => p.Cost.Amount);
        return new()
        {
            Metrics = [new(input.T("Next service", "Servis berikutnya"), next[0].Task), new(input.T("Due in", "Jatuh tempo dalam"), $"{next[0].DaysLeft}", input.T("days", "hari")), new(input.T("Cost in 90 days", "Biaya dalam 90 hari"), Money.Idr(quarter).Rp()), new(input.T("Overdue", "Terlambat"), $"{plan.Count(p => p.IsOverdue)}")],
            Charts = [new(input.T("Days until due", "Hari hingga jatuh tempo"), "", input.T("Days", "Hari"), [new(input.T("Days left", "Sisa hari"), Range(0, next.Count - 1, next.Count), [.. next.Select(p => (double)p.DaysLeft)], SeriesKind.Bar)]) { Categories = [.. next.Select(p => p.Task)], FromZero = true }],
            Tables = [new(input.T("Plan", "Rencana"), [input.T("Task", "Pekerjaan"), input.T("Due date", "Tanggal"), input.T("Due at (km)", "Pada (km)"), input.T("Cost", "Biaya")], [.. next.Select(p => (IReadOnlyList<string>)[p.Task, p.DueDate.ToString("yyyy-MM-dd"), p.DueAtKm.F("0"), p.Cost.Rp()])])],
        };
    }

    private static SampleOutput OneWay(SampleInput input)
    {
        int stops = input.Integer("stops"); double oneWay = input.Number("oneWay");
        // <code one-way-streets>
        // A grid of 9 by 9 junctions, 250 m apart. Inner streets can be one-way; the ring around them is open both ways.
        const int size = 9; const double blockKm = 0.25;
        var random = new Random(7);
        int[] rows = [.. Enumerable.Range(0, size).Select(_ => random.NextDouble() < oneWay / 100 ? random.Next(2) * 2 - 1 : 0)];
        int[] columns = [.. Enumerable.Range(0, size).Select(_ => random.NextDouble() < oneWay / 100 ? random.Next(2) * 2 - 1 : 0)];
        rows[0] = rows[^1] = columns[0] = columns[^1] = 0;
        GeoPoint Junction(int x, int y) => new(-6.2 + y * blockKm / 110.57, 106.8 + x * blockKm / 110.67);
        var places = Enumerable.Range(0, size * size).ToDictionary(i => Junction(i % size, i / size), i => (X: i % size, Y: i / size));

        double Drive(GeoPoint from, GeoPoint to)
        {
            var (start, end) = (places[from], places[to]);
            var blocks = new Dictionary<(int X, int Y), int> { [start] = 0 };
            var open = new Queue<(int X, int Y)>([start]);
            while (open.TryDequeue(out var p) && p != end)
                foreach (int step in new[] { -1, 1 })
                {
                    if (rows[p.Y] != -step && p.X + step is >= 0 and < size && blocks.TryAdd((p.X + step, p.Y), blocks[p] + 1)) open.Enqueue((p.X + step, p.Y));
                    if (columns[p.X] != -step && p.Y + step is >= 0 and < size && blocks.TryAdd((p.X, p.Y + step), blocks[p] + 1)) open.Enqueue((p.X, p.Y + step));
                }
            return blocks[end] * blockKm;
        }

        GeoPoint depot = Junction(0, 0);
        Stop[] deliveries = [.. Enumerable.Range(1, size * size - 1).OrderBy(_ => random.Next()).Take(stops).Select((i, n) => new Stop($"S{n + 1}", Junction(i % size, i / size), 100))];
        RoutePlan plan = RoutePlanner.Plan(depot, deliveries, capacityKg: 2000, Drive);
        // </code>
        var route = plan.Routes[0];
        GeoPoint[] path = [depot, .. route.Stops.Select(s => s.Position), depot];
        double backwards = path.Zip(path.Skip(1), (a, b) => Drive(b, a)).Sum();
        int limited = rows.Concat(columns).Count(d => d != 0);
        string Direction(int d, string plus, string minus) => d == 0 ? input.T("Both ways", "Dua arah") : d > 0 ? plus : minus;
        return new()
        {
            Metrics = [new(input.T("Round trip", "Satu putaran"), plan.TotalKm.F("0.00"), "km"), new(input.T("Same stops, opposite order", "Titik sama, urutan terbalik"), backwards.F("0.00"), "km"), new(input.T("One-way streets", "Jalan satu arah"), $"{limited} / {2 * size}")],
            Charts = [new(input.T("Order of the stops from the depot at 0, 0", "Urutan titik antar dari depo di 0, 0"), input.T("East (km)", "Timur (km)"), input.T("North (km)", "Utara (km)"),
                [new(input.T("Route", "Rute"), [.. path.Select(p => places[p].X * blockKm)], [.. path.Select(p => places[p].Y * blockKm)]), new(input.T("Stops", "Titik antar"), [.. route.Stops.Select(s => places[s.Position].X * blockKm)], [.. route.Stops.Select(s => places[s.Position].Y * blockKm)], SeriesKind.Scatter, Slot: 1)]) { EqualScale = true }],
            Tables = [new(input.T("Streets", "Jalan"), [input.T("Position (km)", "Posisi (km)"), input.T("West to east", "Barat ke timur"), input.T("South to north", "Selatan ke utara")],
                [.. Enumerable.Range(0, size).Select(i => (IReadOnlyList<string>)[(i * blockKm).F("0.00"), Direction(rows[i], input.T("Eastbound", "Ke timur"), input.T("Westbound", "Ke barat")), Direction(columns[i], input.T("Northbound", "Ke utara"), input.T("Southbound", "Ke selatan"))])])],
            Note = input.T("Lines join the stops in order; the car itself follows the streets. The GeoPandas adapter reads real streets with their directions.", "Garis menghubungkan titik antar sesuai urutan; mobilnya sendiri mengikuti jalan. Adaptor GeoPandas membaca jalan sungguhan beserta arahnya."),
        };
    }

    private static SampleOutput Driver(SampleInput input)
    {
        int harsh = input.Integer("harsh"); double limit = input.Number("limit");
        // <code driver-score>
        var start = new DateTimeOffset(2026, 6, 1, 7, 0, 0, TimeSpan.FromHours(7));
        var packets = new List<TelemetryPacket>();
        int[] jolts = [.. Enumerable.Range(1, harsh).Select(i => i * 480 / (harsh + 1) * 5)];
        double latitude = -6.20, odometer = 48_000;
        for (int s = 0; s < 2400; s += 5)
        {
            double kph = s is > 900 and < 1080 ? 0 : 45 + 40 * Math.Sin(s / 180.0);     // one long stop with the engine on
            latitude += kph / 3600 * 5 / 110.57;
            odometer += kph / 3600 * 5;
            packets.Add(new("V-1", start.AddSeconds(s), new(latitude, 106.8), kph, IgnitionOn: true, odometer, AccelerationMs2: jolts.Contains(s) ? -4.5 : 0.3, LateralMs2: 0.5));
        }

        Trip trip = TripAnalyzer.Detect(packets).Single();
        DriverBehavior driver = TripAnalyzer.Score(trip, speedLimitKph: limit);
        // </code>
        double[] minutes = [.. packets.Select(p => (p.Time - start).TotalMinutes)];
        return new()
        {
            Metrics = [new(input.T("Driver score", "Skor pengemudi"), driver.Score.F("0"), "/ 100"), new(input.T("Harsh braking", "Pengereman mendadak"), $"{driver.HarshBraking}"), new(input.T("Idling", "Mesin menyala diam"), driver.IdleMinutes.F("0.0"), input.T("min", "menit")), new(input.T("Distance", "Jarak"), trip.DistanceKm.F("0.0"), "km"), new(input.T("Average speed", "Kecepatan rata-rata"), trip.AverageSpeedKph.F("0"), "km/h")],
            Charts = [new(input.T("Speed during the trip", "Kecepatan selama perjalanan"), input.T("Time (min)", "Waktu (menit)"), "km/h", [new(input.T("Speed", "Kecepatan"), minutes, [.. packets.Select(p => p.SpeedKph)])]) { References = [new(input.T("Speed limit", "Batas kecepatan"), limit)] }],
        };
    }

    private static async Task<SampleOutput> Service(SampleInput input, CancellationToken cancellationToken)
    {
        var fault = input.Choice<VirtualFault>("fault"); int stock = input.Integer("stock"); string language = input.Language;
        // <code service-workflow>
        VehicleDefinition definition = VehicleCatalog.Sedan;
        var vehicle = new VehicleInstance { Id = "V-1", DefinitionId = definition.Id, Vin = Vin.Create("MHK", "GR15S", 2026, "J000123"), OdometerKm = 24_310, BuiltOn = new(2026, 1, 10) };
        var technician = OperationContext.Simulated("technician-2");

        // 1. Scan
        await using var link = new SimulatedDiagnosticLink(new VirtualVehicle(vehicle.Vin).Inject(fault));
        var diagnostics = new DiagnosticService();
        DiagnosticSession before = await diagnostics.ScanAsync(link, technician, vehicle.Id, vehicle.OdometerKm);

        // 2. Open the work order; parts in stock are reserved
        PartsCatalog catalog = SamplePartsCatalog.Create();
        var inventory = new PartsInventory();
        if (stock > 0) foreach (Part part in catalog.Parts) inventory.Receive(part.PartNumber, "A1", stock);
        var workshop = new WorkshopService(catalog, inventory, new InMemoryRepository<WorkOrder>(), new InMemoryRepository<ServiceRecord>());
        WorkRequest[] work = before.Recommendations.Count > 0
            ? [.. before.Recommendations.Select(r => new WorkRequest(r.ComponentId, r.Action.Get(language), r.Codes))]
            : [new WorkRequest("oil-filter", language == "id" ? "Servis berkala" : "Regular service", [])];
        WorkOrder order = await workshop.OpenAsync(vehicle, definition, "C-1", work, before.Id);

        // 3. Repair, clear the codes and scan again
        if (!order.WaitingForParts)
        {
            WorkOrderStatus[] steps = [WorkOrderStatus.AwaitingApproval, WorkOrderStatus.Approved, WorkOrderStatus.InProgress, WorkOrderStatus.QualityCheck, WorkOrderStatus.Completed];
            foreach (WorkOrderStatus step in steps) order = await workshop.MoveAsync(order.Id, step, "technician-2");
            await diagnostics.ClearCodesAsync(link, technician, vehicle.Id);
        }
        DiagnosticSession after = await diagnostics.ScanAsync(link, technician, vehicle.Id, vehicle.OdometerKm);
        string report = ServiceReport.ToMarkdown(order, vehicle, definition, language);
        // </code>
        return new()
        {
            Metrics = [new(input.T("Work order", "Perintah kerja"), order.WaitingForParts ? input.T("Waiting for parts", "Menunggu suku cadang") : input.T("Completed", "Selesai")), new(input.T("Total", "Total"), order.Total.Rp()), new(input.T("Health before", "Kesehatan sebelum"), before.HealthScore.F("0"), "/ 100"), new(input.T("Health after", "Kesehatan sesudah"), after.HealthScore.F("0"), "/ 100")],
            Document = report,
            Note = input.T("The virtual vehicle keeps its measured values, so only the trouble codes disappear after the repair.", "Kendaraan virtual mempertahankan nilai ukurnya, sehingga setelah perbaikan hanya kode masalah yang hilang."),
        };
    }

    private static SampleOutput Attention(SampleInput input)
    {
        double blink = input.Number("blink"), threshold = input.Number("threshold");
        // <code driver-attention>
        var monitor = new AttentionMonitor(tiredShare: threshold / 100);
        var start = new DateTimeOffset(2026, 6, 1, 22, 0, 0, TimeSpan.FromHours(7));
        var states = new List<(double Minute, AttentionState State)>();
        double phase = 0;
        for (int frame = 0; frame < 5 * 60 * 10; frame++)       // five minutes at ten frames per second
        {
            double second = frame / 10.0;
            // Blinks every four seconds; they start short and get longer after the first minute.
            double length = 0.15 + Math.Max(0, blink - 0.15) * Math.Clamp((second - 60) / 180, 0, 1);
            phase = (phase + 0.1) % 4;
            AttentionState state = monitor.Add(new EyeSample(start.AddSeconds(second), Closure: phase < length ? 1 : 0.1));
            states.Add((second / 60, state));
        }
        // </code>
        var last = states[^1].State;
        int tired = states.FindIndex(s => s.State.Attention is DriverAttention.Tired or DriverAttention.Microsleep);
        string Name(DriverAttention a) => a switch { DriverAttention.Alert => input.T("Alert", "Waspada"), DriverAttention.Tired => input.T("Tired", "Mengantuk"), DriverAttention.Microsleep => input.T("Microsleep", "Tertidur sesaat"), _ => input.T("Unknown", "Belum diketahui") };
        var shown = states.Where((_, i) => i % 10 == 0).ToArray();
        return new()
        {
            Metrics = [new(input.T("At the end", "Di akhir"), Name(last.Attention)), new(input.T("Eyes closed, last minute", "Mata tertutup, semenit terakhir"), (100 * last.ClosedShare).F("0"), "%"), tired < 0 ? new(input.T("First warning", "Peringatan pertama"), input.T("None", "Tidak ada")) : new(input.T("First warning", "Peringatan pertama"), states[tired].Minute.F("0.0"), input.T("min", "menit"))],
            Charts = [new(input.T("Share of the last minute with closed eyes", "Porsi semenit terakhir dengan mata tertutup"), input.T("Time (min)", "Waktu (menit)"), "%", [new(input.T("Eyes closed", "Mata tertutup"), [.. shown.Select(s => s.Minute)], [.. shown.Select(s => 100 * s.State.ClosedShare)])]) { FromZero = true, References = [new(input.T("Tired", "Mengantuk"), threshold)] }],
            Note = input.T("The blinks are simulated. The MediaPipe adapter reads eyes from a camera. This is an aid and not a safety system.", "Kedipannya hasil simulasi. Adaptor MediaPipe membaca mata dari kamera. Ini alat bantu, bukan sistem keselamatan."),
        };
    }

    private static SampleOutput Fitment(SampleInput input)
    {
        var vehicle = input.Vehicle; double demand = input.Number("demand"), leadTime = input.Number("leadTime");
        // <code parts-fitment>
        PartsCatalog catalog = SamplePartsCatalog.Create();
        Part[] fitting = [.. catalog.Parts.Where(p => catalog.Fits(p.PartNumber, vehicle)).OrderBy(p => p.ComponentId)];

        var policy = new StockPolicy(DailyDemand: demand, DemandDeviation: demand * 0.6, LeadTimeDays: leadTime, OrderCost: 75_000);
        double reorderPoint = policy.ReorderPoint;
        int[] quantities = [.. fitting.Select(p => policy.OrderQuantity(p.Price))];
        // </code>
        return new()
        {
            Metrics = [new(input.T("Parts that fit", "Suku cadang cocok"), $"{fitting.Length} / {catalog.Parts.Count}"), new(input.T("Reorder at", "Pesan ulang pada"), reorderPoint.F("0.0"), input.T("in stock", "stok")), new(input.T("Safety stock", "Stok pengaman"), policy.SafetyStock.F("0.0"))],
            Tables = [new(input.T("Parts", "Suku cadang"), [input.T("Number", "Nomor"), input.T("Name", "Nama"), input.T("Source", "Sumber"), input.T("Price", "Harga"), input.T("Replaced by", "Digantikan oleh"), input.T("Order quantity", "Jumlah pesan")], [.. fitting.Select((p, i) => (IReadOnlyList<string>)[p.PartNumber, p.Name, p.Source == PartSource.Oem ? "OEM" : "Aftermarket", p.Price.Rp(), p.SupersededBy ?? "-", $"{quantities[i]}"])])],
        };
    }

    private static SampleOutput Quote(SampleInput input)
    {
        double discount = input.Number("discount"), downPayment = input.Number("downPayment"), rate = input.Number("rate"); int months = input.Integer("months");
        // <code quotation>
        var car = new StockVehicle("K-104", "gravi-sedan-15", "Teal", Cost: Money.Idr(238_000_000), ListPrice: Money.Idr(268_000_000), ReceivedOn: new(2026, 4, 2));
        var offer = new Quotation("Q-1", "C-1", car, [new("Floor mats", Money.Idr(1_500_000)), new("Dash camera", Money.Idr(2_400_000))],
            DiscountPercent: (decimal)discount, TradeIn: Money.Idr(60_000_000), TaxRate: 0.11m, ValidUntil: new(2026, 7, 1));

        FinancePlan finance = offer.Finance((decimal)downPayment / 100, (decimal)rate / 100, months);
        // </code>
        double[] m = [.. finance.Schedule.Select(i => (double)i.Month)];
        return new()
        {
            Metrics = [new(input.T("Monthly payment", "Angsuran bulanan"), finance.MonthlyPayment.Rp()), new(input.T("Payable", "Harga akhir"), offer.Payable.Rp()), new(input.T("Total interest", "Total bunga"), finance.TotalInterest.Rp()), new(input.T("Dealer margin", "Margin dealer"), offer.Margin.Rp())],
            Charts = [new(input.T("Remaining loan", "Sisa pinjaman"), input.T("Month", "Bulan"), input.T("Rp million", "Rp juta"), [new(input.T("Balance", "Saldo"), m, [.. finance.Schedule.Select(i => i.Balance.Millions())])]) { FromZero = true },
                new(input.T("What each payment covers", "Isi setiap angsuran"), input.T("Month", "Bulan"), input.T("Rp million", "Rp juta"), [new(input.T("Principal", "Pokok"), m, [.. finance.Schedule.Select(i => i.Principal.Millions())]), new(input.T("Interest", "Bunga"), m, [.. finance.Schedule.Select(i => i.Interest.Millions())], Slot: 1)]) { FromZero = true }],
        };
    }

    private static SampleOutput TradeIn(SampleInput input)
    {
        var vehicle = input.Vehicle; int age = input.Integer("age"); double distance = input.Number("distance"), health = input.Number("health"); var condition = input.Choice<VehicleCondition>("condition");
        // <code trade-in>
        Money newPrice = Money.Idr(268_000_000);
        Money value = TradeInValuation.Estimate(newPrice, vehicle, distance, age, condition, health);

        double kmPerYear = age > 0 ? distance / age : 15_000;
        double[] millions = [.. Enumerable.Range(0, 16).Select(year =>
            (double)TradeInValuation.Estimate(newPrice, vehicle, year * kmPerYear, year, condition, health).Amount / 1e6)];
        // </code>
        return new()
        {
            Metrics = [new(input.T("Estimated value", "Perkiraan nilai"), value.Rp()), new(input.T("Of the new price", "Dari harga baru"), (100 * (double)(value.Amount / newPrice.Amount)).F("0"), "%"), new(input.T("Loss next year", "Penurunan tahun depan"), age < 15 ? (millions[age] - millions[age + 1]).F("0.0") : "-", input.T("Rp million", "juta rupiah"))],
            Charts = [new(input.T("Value over the years", "Nilai selama bertahun-tahun"), input.T("Age (years)", "Usia (tahun)"), input.T("Rp million", "Rp juta"), [new(input.T("Value", "Nilai"), Range(0, 15, 16), millions)]) { FromZero = true, References = [new(input.T("Today", "Saat ini"), age, true)] }],
            Note = input.T("The new price is the same example value for every vehicle. Adjust the rates to your market.", "Harga baru memakai contoh yang sama untuk semua kendaraan. Sesuaikan tingkat penyusutan dengan pasar Anda."),
        };
    }

    private static SampleOutput Pipeline(SampleInput input)
    {
        int leads = input.Integer("leads"), days = input.Integer("days");
        // <code sales-pipeline>
        var today = new DateOnly(2026, 6, 1);
        var random = new Random(12);
        LeadStage[] open = [LeadStage.New, LeadStage.Contacted, LeadStage.TestDrive, LeadStage.Negotiation];
        Lead[] pipeline = [.. Enumerable.Range(1, leads).Select(i => new Lead($"L-{i}", $"Customer {i}", "gravi-sedan-15",
            open[(int)(Math.Pow(random.NextDouble(), 1.5) * 4)], Money.Idr(268_000_000), today.AddDays(-random.Next(16))))];

        Money expected = SalesPipeline.Forecast(pipeline);
        IReadOnlyDictionary<LeadStage, int> funnel = SalesPipeline.Funnel(pipeline);
        IReadOnlyList<Lead> callToday = SalesPipeline.NeedsFollowUp(pipeline, today, days);
        // </code>
        string Stage(LeadStage s) => s switch { LeadStage.New => input.T("New", "Baru"), LeadStage.Contacted => input.T("Contacted", "Dihubungi"), LeadStage.TestDrive => "Test drive", _ => input.T("Negotiation", "Negosiasi") };
        return new()
        {
            Metrics = [new(input.T("Expected sales", "Perkiraan penjualan"), expected.Rp()), new(input.T("Need a call", "Perlu dihubungi"), $"{callToday.Count}"), new(input.T("Open leads", "Prospek terbuka"), $"{pipeline.Length}")],
            Charts = [new(input.T("Leads per stage", "Prospek per tahap"), "", input.T("Leads", "Prospek"), [new(input.T("Leads", "Prospek"), [0, 1, 2, 3], [.. open.Select(s => (double)funnel.GetValueOrDefault(s))], SeriesKind.Bar)]) { Categories = [.. open.Select(Stage)], FromZero = true }],
            Tables = [new(input.T("Call first", "Hubungi lebih dulu"), [input.T("Customer", "Pelanggan"), input.T("Stage", "Tahap"), input.T("Last contact", "Kontak terakhir")], [.. callToday.Take(10).Select(l => (IReadOnlyList<string>)[l.CustomerName, Stage(l.Stage), l.LastContact.ToString("yyyy-MM-dd")])])],
        };
    }
}
