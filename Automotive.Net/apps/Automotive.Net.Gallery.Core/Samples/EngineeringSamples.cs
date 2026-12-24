using Automotive.Net.Components;
using Automotive.Net.Design;
using Automotive.Net.Engine;
using Automotive.Net.EV;
using Automotive.Net.Mechanics;
using Automotive.Net.Powertrain;
using Automotive.Net.Units;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;
using static Automotive.Net.Gallery.Samples.Shared;

namespace Automotive.Net.Gallery.Samples;

internal static class EngineeringSamples
{
    private static readonly ChoiceParameter Combustion = ChoiceParameter.Vehicle(v => v.Engine is not null);
    private static readonly ChoiceParameter Electric = ChoiceParameter.Vehicle(v => v.Powertrain == PowertrainKind.BatteryElectric);

    public static IEnumerable<GallerySample> All =>
    [
        new("suspension", Workspace.Mechanical, L("Double wishbone kinematics", "Kinematika double wishbone"),
            L("How camber and track change while the wheel moves up and down.", "Perubahan camber dan lebar jejak saat roda bergerak naik turun."),
            [new NumberParameter("travel", L("Wheel travel", "Gerak roda"), 40, 110, 5, 80, "mm"), new NumberParameter("lift", L("Raise inner upper joint", "Naikkan sendi dalam atas"), -30, 30, 2, 0, "mm")], Sync(Suspension)),
        new("ride", Workspace.Mechanical, L("Ride comfort", "Kenyamanan berkendara"),
            L("A quarter-car model drives over an ISO 8608 road. Tune spring and damper for comfort or grip.", "Model seperempat mobil melintasi jalan ISO 8608. Atur pegas dan peredam untuk kenyamanan atau cengkeraman."),
            [ChoiceParameter.Of("road", L("Road", "Jalan"), RoadClass.C, (RoadClass.A, L("A, smooth", "A, mulus")), (RoadClass.B, L("B, good", "B, baik")), (RoadClass.C, L("C, average", "C, sedang")), (RoadClass.D, L("D, poor", "D, buruk"))),
             new NumberParameter("spring", L("Spring rate", "Kekakuan pegas"), 12, 50, 1, 22, "N/mm"), new NumberParameter("damping", L("Damping", "Redaman"), 400, 4000, 100, 1500, "N·s/m"), new NumberParameter("speed", L("Speed", "Kecepatan"), 20, 120, 5, 60, "km/h")], Sync(Ride)),
        new("beam", Workspace.Mechanical, L("Size a frame rail", "Tentukan ukuran rangka"),
            L("Stress, deflection and first frequency of a rectangular tube, compared across materials.", "Tegangan, lendutan, dan frekuensi pertama tabung persegi, dibandingkan antar material."),
            [new NumberParameter("height", L("Height", "Tinggi"), 40, 160, 5, 80, "mm"), new NumberParameter("wall", L("Wall thickness", "Tebal dinding"), 1, 6, 0.25, 2.5, "mm"), new NumberParameter("load", L("Load at the centre", "Beban di tengah"), 1, 30, 1, 8, "kN")], Sync(Beam)),
        new("brakes", Workspace.Mechanical, L("Brake disc temperature", "Suhu cakram rem"),
            L("Repeated stops heat the front discs. See when fade becomes likely.", "Pengereman berulang memanaskan cakram depan. Lihat kapan fading mungkin terjadi."),
            [ChoiceParameter.Vehicle(v => !v.IsTwoWheeler && v.Category is not (VehicleCategory.Truck or VehicleCategory.Bus)), new NumberParameter("speed", L("Speed before braking", "Kecepatan sebelum mengerem"), 60, 180, 10, 120, "km/h"), new NumberParameter("stops", L("Number of stops", "Jumlah pengereman"), 1, 15, 1, 10)], Sync(Brakes)),

        new("engine-map", Workspace.Engine, L("Torque, power and consumption", "Torsi, daya, dan konsumsi"),
            L("Full-load curves and fuel consumption at the load you choose.", "Kurva beban penuh dan konsumsi bahan bakar pada beban pilihan."),
            [Combustion, new NumberParameter("load", L("Load", "Beban"), 10, 100, 5, 40, "%")], Sync(EngineMap)),
        new("combustion", Workspace.Engine, L("Cylinder pressure", "Tekanan silinder"),
            L("One compression and expansion stroke with heat release and wall heat loss.", "Satu langkah kompresi dan ekspansi dengan pelepasan panas dan rugi panas dinding."),
            [Combustion, new NumberParameter("rpm", L("Engine speed", "Putaran mesin"), 1000, 6000, 250, 2500, "rpm"), new NumberParameter("start", L("Start of combustion", "Awal pembakaran"), -40, 5, 1, -15, "°CA"), new NumberParameter("boost", L("Intake pressure", "Tekanan masuk"), 40, 220, 5, 95, "kPa")], Sync(Pressure)),
        new("gearing", Workspace.Engine, L("Gearing and climbing ability", "Rasio gigi dan daya tanjak"),
            L("Tractive force in each gear against road resistance.", "Gaya traksi tiap gigi dibandingkan hambatan jalan."),
            [ChoiceParameter.Vehicle(v => v.Powertrain == PowertrainKind.Combustion), new NumberParameter("grade", L("Road grade", "Kemiringan jalan"), 0, 30, 1, 0, "%")], Sync(Gearing)),

        new("charging", Workspace.Ev, L("Fast charging curve", "Kurva pengisian cepat"),
            L("Power falls as the battery fills or when it is cold.", "Daya turun saat baterai makin penuh atau saat suhunya rendah."),
            [Electric, new NumberParameter("charger", L("Charger power", "Daya pengisi"), 7, 250, 1, 100, "kW"), new NumberParameter("from", L("Start of charge", "SOC awal"), 0, 70, 5, 10, "%"), new NumberParameter("to", L("End of charge", "SOC akhir"), 75, 100, 5, 80, "%"), new NumberParameter("temperature", L("Battery temperature", "Suhu baterai"), -10, 45, 5, 25, "°C")], Sync(Charging)),
        new("battery-ageing", Workspace.Ev, L("Battery ageing", "Penuaan baterai"),
            L("State of health over the years for your climate, distance and share of fast charging.", "Kesehatan baterai selama bertahun-tahun menurut iklim, jarak, dan porsi pengisian cepat."),
            [Electric, new NumberParameter("temperature", L("Mean battery temperature", "Suhu rata-rata baterai"), 10, 45, 1, 32, "°C"), new NumberParameter("annualKm", L("Distance per year", "Jarak per tahun"), 5000, 60000, 1000, 18000, "km"), new NumberParameter("fastShare", L("Fast charging", "Pengisian cepat"), 0, 100, 5, 20, "%")], Sync(Ageing)),
        new("soc-estimation", Workspace.Ev, L("Estimate state of charge", "Perkirakan state of charge"),
            L("An extended Kalman filter corrects a wrong starting value and a biased current sensor.", "Extended Kalman filter mengoreksi nilai awal yang salah dan sensor arus yang bias."),
            [Electric, new NumberParameter("initialError", L("Error at the start", "Kesalahan awal"), -30, 30, 5, -20, "%"), new NumberParameter("bias", L("Current sensor bias", "Bias sensor arus"), -5, 5, 0.5, 2, "A")], Sync(SocEstimation)),
        new("motor", Workspace.Ev, L("Motor efficiency", "Efisiensi motor"),
            L("Peak torque and efficiency over speed at part load.", "Torsi puncak dan efisiensi terhadap putaran pada beban parsial."),
            [Electric, new NumberParameter("share", L("Share of peak torque", "Bagian dari torsi puncak"), 5, 100, 5, 30, "%")], Sync(Motor)),
    ];

    private static SampleOutput Suspension(SampleInput input)
    {
        double travel = input.Number("travel"), lift = input.Number("lift");
        // <code suspension>
        var original = DoubleWishboneGeometry.Default;
        var geometry = original with { UpperInner = original.UpperInner with { Y = original.UpperInner.Y + (float)(lift / 1000) } };

        IReadOnlyList<SuspensionState> sweep = SuspensionKinematics.Sweep(geometry, -travel, travel);
        SuspensionState design = SuspensionKinematics.Solve(geometry, 0);
        double camberGain = (sweep[^1].CamberDeg - sweep[0].CamberDeg) / (2 * travel) * 1000; // degrees per metre
        // </code>
        double[] x = [.. sweep.Select(s => s.TravelMm)];
        return new()
        {
            Metrics = [new(input.T("Camber gain", "Perubahan camber"), camberGain.F("0.0"), "°/m"), new(input.T("Roll centre height", "Tinggi pusat guling"), design.RollCenterHeightMm.F("0"), "mm"), new(input.T("Camber in full bump", "Camber saat tertekan penuh"), sweep[^1].CamberDeg.F("0.00"), "°"), new(input.T("Largest track change", "Perubahan jejak terbesar"), sweep.Max(s => Math.Abs(s.TrackChangeMm)).F("0.0"), "mm")],
            Charts =
            [
                new(input.T("Camber", "Camber"), input.T("Wheel travel, up is positive (mm)", "Gerak roda, naik positif (mm)"), input.T("Camber (degrees)", "Camber (derajat)"), [new("Camber", x, [.. sweep.Select(s => s.CamberDeg)])]),
                new(input.T("Track change", "Perubahan jejak"), input.T("Wheel travel (mm)", "Gerak roda (mm)"), input.T("Change (mm)", "Perubahan (mm)"), [new(input.T("Track change", "Perubahan jejak"), x, [.. sweep.Select(s => s.TrackChangeMm)])]),
            ],
        };
    }

    private static SampleOutput Ride(SampleInput input)
    {
        var road = input.Choice<RoadClass>("road"); double spring = input.Number("spring"), damping = input.Number("damping"), speed = input.Number("speed");
        // <code ride>
        QuarterCar car = QuarterCar.Passenger with { SpringRate = spring * 1000, Damping = damping };
        RideResult ride = RideSimulator.Run(car, road, Speed.FromKilometersPerHour(speed));

        var (body, wheelHop) = car.NaturalFrequencies();
        double[] hertz = [.. Enumerable.Range(1, 120).Select(i => i * 0.2)];
        double[] transmissibility = [.. hertz.Select(car.Transmissibility)];
        // </code>
        string feel = ride.ComfortRms switch { < 0.315 => input.T("Comfortable", "Nyaman"), < 0.63 => input.T("A little uncomfortable", "Sedikit tidak nyaman"), < 1 => input.T("Fairly uncomfortable", "Cukup tidak nyaman"), < 1.6 => input.T("Uncomfortable", "Tidak nyaman"), _ => input.T("Very uncomfortable", "Sangat tidak nyaman") };
        int take = Math.Min(ride.Time.Length, ride.Time.Count(t => t <= 5)), step = Math.Max(1, take / 600);
        int[] pick = [.. Enumerable.Range(0, take / step).Select(i => i * step)];
        return new()
        {
            Metrics = [new(input.T("Weighted acceleration", "Percepatan terbobot"), ride.ComfortRms.F("0.00"), "m/s²"), new(input.T("ISO 2631 rating", "Penilaian ISO 2631"), feel), new(input.T("Damping ratio", "Rasio redaman"), car.DampingRatio.F("0.00")), new(input.T("Tyre load variation", "Variasi beban ban"), (ride.TireLoadVariation * 100).F("0"), "%"), new(input.T("Body frequency", "Frekuensi bodi"), body.F("0.00"), "Hz"), new(input.T("Wheel hop", "Lompatan roda"), wheelHop.F("0.0"), "Hz")],
            Charts =
            [
                new(input.T("Body acceleration, first 5 seconds", "Percepatan bodi, 5 detik pertama"), input.T("Time (s)", "Waktu (s)"), "m/s²", [new(input.T("Acceleration", "Percepatan"), [.. pick.Select(i => ride.Time[i])], [.. pick.Select(i => ride.BodyAcceleration[i])])]),
                new(input.T("Transmissibility from road to body", "Transmisibilitas dari jalan ke bodi"), input.T("Frequency (Hz)", "Frekuensi (Hz)"), input.T("Ratio", "Rasio"), [new(input.T("Transmissibility", "Transmisibilitas"), hertz, transmissibility)]) { References = [new(input.T("No change", "Tanpa perubahan"), 1)] },
            ],
        };
    }

    private static SampleOutput Beam(SampleInput input)
    {
        double height = input.Number("height"), wall = input.Number("wall"), load = input.Number("load");
        // <code beam>
        var section = BeamSection.RectangularTube(width: 0.05, height: height / 1000, wall: wall / 1000);
        var results = MaterialCatalog.All
            .Select(material => (material, beam: BeamCalculator.PointLoad(BeamSupport.SimplySupported, section, material, Length.FromMeters(1.2), Force.FromKilonewtons(load))))
            .OrderBy(r => r.beam.MassKg)
            .ToList();

        var lightestSafe = results.FirstOrDefault(r => r.beam.SafetyFactor >= 1.5);
        // </code>
        return new()
        {
            Metrics = [new(input.T("Lightest with safety factor 1.5", "Teringan dengan faktor keamanan 1,5"), lightestSafe.material?.Name ?? input.T("None. Increase height or wall thickness.", "Tidak ada. Tambah tinggi atau tebal dinding.")), new(input.T("Stress", "Tegangan"), results[0].beam.StressMpa.F("0"), "MPa"), new(input.T("Section area", "Luas penampang"), (section.Area * 1e6).F("0"), "mm²")],
            Charts = [new(input.T("Safety factor against yield", "Faktor keamanan terhadap luluh"), "", input.T("Safety factor", "Faktor keamanan"), [new(input.T("Safety factor", "Faktor keamanan"), Range(0, results.Count - 1, results.Count), [.. results.Select(r => r.beam.SafetyFactor)], SeriesKind.Bar)]) { Categories = [.. results.Select(r => r.material.Name)], References = [new(input.T("Target 1.5", "Target 1,5"), 1.5)], FromZero = true }],
            Tables = [new(input.T("Materials", "Material"), [input.T("Material", "Material"), input.T("Mass (kg)", "Massa (kg)"), input.T("Safety factor", "Faktor keamanan"), input.T("Deflection (mm)", "Lendutan (mm)"), input.T("First frequency (Hz)", "Frekuensi pertama (Hz)")],
                [.. results.Select(r => (IReadOnlyList<string>)[r.material.Name, r.beam.MassKg.F("0.00"), r.beam.SafetyFactor.F("0.00"), r.beam.DeflectionMm.F("0.00"), r.beam.FirstFrequencyHz.F("0")])])],
            Note = input.T("Beam theory for a 1.2 m span. Joints, local buckling and crash loads need a detailed model.", "Teori balok untuk bentang 1,2 m. Sambungan, tekuk lokal, dan beban tabrak memerlukan model rinci."),
        };
    }

    private static SampleOutput Brakes(SampleInput input)
    {
        var vehicle = input.Vehicle; double speed = input.Number("speed"); int stops = input.Integer("stops");
        // <code brakes>
        BrakeDisc disc = BrakeDisc.PassengerFront;
        Mass loaded = vehicle.Mass.MaxGross;
        var (time, celsius) = disc.RepeatedStops(loaded, Speed.FromKilometersPerHour(speed), stops);

        double risePerStop = disc.RisePerStop(loaded, Speed.FromKilometersPerHour(speed), discEnergyShare: 0.35);
        // </code>
        int step = Math.Max(1, time.Length / 600);
        int[] pick = [.. Enumerable.Range(0, (time.Length + step - 1) / step).Select(i => i * step)];
        return new()
        {
            Metrics = [new(input.T("Peak temperature", "Suhu puncak"), celsius.Max().F("0"), "°C"), new(input.T("Rise per stop", "Kenaikan per pengereman"), risePerStop.F("0"), "°C"), new(input.T("Fade risk", "Risiko fading"), celsius.Max() > 500 ? input.T("High", "Tinggi") : celsius.Max() > 350 ? input.T("Moderate", "Sedang") : input.T("Low", "Rendah"))],
            Charts = [new(input.T("Front disc temperature", "Suhu cakram depan"), input.T("Time (s)", "Waktu (s)"), "°C", [new(input.T("Disc", "Cakram"), [.. pick.Select(i => time[i])], [.. pick.Select(i => celsius[i])])]) { References = [new(input.T("Fade likely", "Rawan fading"), 500)] }],
            Note = input.T("Loaded vehicle, stops every 30 seconds at 5 m/s². The same standard disc is used for every vehicle.", "Kendaraan bermuatan penuh, mengerem tiap 30 detik pada 5 m/s². Cakram standar yang sama dipakai untuk semua kendaraan."),
        };
    }

    private static SampleOutput EngineMap(SampleInput input)
    {
        var vehicle = input.Vehicle; double load = input.Number("load");
        // <code engine-map>
        var engine = new EnginePerformance(vehicle.Engine!);
        TorquePoint[] curve = [.. vehicle.Engine!.FullLoadTorque];

        double[] rpm = [.. Enumerable.Range(0, 60).Select(i => curve[0].Rpm + (curve[^1].Rpm - curve[0].Rpm) * i / 59)];
        double[] torque = [.. rpm.Select(engine.MaxTorque)];
        double[] kilowatts = [.. rpm.Zip(torque, (n, m) => n * Math.PI / 30 * m / 1000)];
        double[] consumption = [.. rpm.Zip(torque, (n, m) => engine.Bsfc(n, m * load / 100))]; // g/kWh
        // </code>
        return new()
        {
            Metrics = [new(input.T("Peak torque", "Torsi puncak"), engine.PeakTorque.TorqueNm.F("0"), $"Nm @ {engine.PeakTorque.Rpm.F("0")} rpm"), new(input.T("Peak power", "Daya puncak"), engine.PeakPower.Kilowatts.F("0"), $"kW @ {engine.PeakPowerRpm.F("0")} rpm"), new(input.T("Displacement", "Kapasitas mesin"), vehicle.Engine.Displacement().CubicCentimeters.F("0"), "cc"), new(input.T("Best consumption at this load", "Konsumsi terbaik pada beban ini"), consumption.Min().F("0"), "g/kWh")],
            Charts =
            [
                new(input.T("Full-load torque", "Torsi beban penuh"), input.T("Engine speed (rpm)", "Putaran mesin (rpm)"), "Nm", [new(input.T("Torque", "Torsi"), rpm, torque)]) { FromZero = true },
                new(input.T("Full-load power", "Daya beban penuh"), input.T("Engine speed (rpm)", "Putaran mesin (rpm)"), "kW", [new(input.T("Power", "Daya"), rpm, kilowatts)]) { FromZero = true },
                new(input.T($"Specific consumption at {load.F("0")}% load", $"Konsumsi spesifik pada beban {load.F("0")}%"), input.T("Engine speed (rpm)", "Putaran mesin (rpm)"), "g/kWh", [new(input.T("Consumption", "Konsumsi"), rpm, consumption)]),
            ],
        };
    }

    private static SampleOutput Pressure(SampleInput input)
    {
        var vehicle = input.Vehicle; double rpm = input.Number("rpm"), start = input.Number("start"), boost = input.Number("boost");
        // <code combustion>
        CombustionResult cycle = CombustionSimulator.Run(vehicle.Engine!, new CombustionSettings
        {
            Rpm = rpm,
            StartOfCombustionDeg = start,
            ManifoldPressureKpa = boost,
        });
        // </code>
        string advice = cycle.Ca50 switch { < 4 => input.T("Early: retard combustion to lower peak pressure", "Terlalu awal: mundurkan pembakaran untuk menurunkan tekanan puncak"), > 13 => input.T("Late: advance combustion to gain work", "Terlambat: majukan pembakaran untuk menambah kerja"), _ => input.T("Close to optimum", "Mendekati optimum") };
        int step = Math.Max(1, cycle.CrankAngle.Length / 500);
        int[] pick = [.. Enumerable.Range(0, (cycle.CrankAngle.Length + step - 1) / step).Select(i => i * step)];
        double[] angle = [.. pick.Select(i => cycle.CrankAngle[i])];
        return new()
        {
            Metrics = [new(input.T("Peak pressure", "Tekanan puncak"), cycle.PeakPressureBar.F("0"), $"bar @ {cycle.PeakPressureAngle.F("0")}°"), new("IMEP", cycle.ImepBar.F("0.0"), "bar"), new(input.T("Indicated efficiency", "Efisiensi indikasi"), (cycle.IndicatedEfficiency * 100).F("0.0"), "%"), new(input.T("Half of the fuel burned at", "Setengah bahan bakar terbakar pada"), cycle.Ca50.F("0.0"), "°"), new(input.T("Timing", "Waktu pembakaran"), advice)],
            Charts =
            [
                new(input.T("Cylinder pressure", "Tekanan silinder"), input.T("Crank angle, 0 is top dead centre (°)", "Sudut engkol, 0 = titik mati atas (°)"), "bar", [new(input.T("Pressure", "Tekanan"), angle, [.. pick.Select(i => cycle.PressureBar[i])])]) { References = [new(input.T("Start of combustion", "Awal pembakaran"), start, true)] },
                new(input.T("Pressure and volume", "Tekanan dan volume"), input.T("Cylinder volume (litres)", "Volume silinder (liter)"), "bar", [new(input.T("Cycle", "Siklus"), [.. pick.Select(i => cycle.VolumeLiters[i])], [.. pick.Select(i => cycle.PressureBar[i])])]),
            ],
        };
    }

    private static SampleOutput Gearing(SampleInput input)
    {
        var vehicle = input.Vehicle; double grade = input.Number("grade");
        // <code gearing>
        var gearing = new GearingAnalysis(vehicle);
        IReadOnlyList<GearAnalysis> gears = gearing.Gears();
        var (topSpeed, topGear) = gearing.TopSpeed();

        double mass = vehicle.Mass.Curb.Kilograms + 75;
        double Resistance(double kph) => RoadLoad.Total(vehicle, mass, kph / 3.6, grade / 100);
        // </code>
        // The palette has four colours, so the chart shows the first, second, middle and top gear.
        int[] shown = [.. new[] { 1, 2, (gears.Count + 3) / 2, gears.Count }.Distinct()];
        var series = shown.Select((g, slot) =>
        {
            double max = gears[g - 1].SpeedAtRedlineKph, min = max * 0.18;
            double[] x = Range(min, max, 60);
            return new ChartSeries(input.T($"Gear {g}", $"Gigi {g}"), x, [.. x.Select(k => gearing.TractiveForce(g, k / 3.6))], Slot: slot);
        }).ToList();
        double[] all = Range(0, gears[^1].SpeedAtRedlineKph, 60);
        double limit = gearing.TractiveForce(1, gears[0].SpeedAtRedlineKph / 3.6 * 0.4);
        return new()
        {
            Metrics = [new(input.T("Top speed on a level road", "Kecepatan tertinggi di jalan datar"), topSpeed.KilometersPerHour.F("0"), input.T($"km/h in gear {topGear}", $"km/jam di gigi {topGear}")), new(input.T("Steepest grade in first gear", "Tanjakan maksimum di gigi 1"), gears[0].MaxGradePercent.F("0"), "%"), new(input.T("Resistance at 60 km/h", "Hambatan pada 60 km/jam"), Resistance(60).F("0"), "N")],
            Charts = [new(input.T("Tractive force", "Gaya traksi"), input.T("Speed (km/h)", "Kecepatan (km/jam)"), "N", [.. series]) { FromZero = true, References = [new(input.T("Resistance at 60 km/h", "Hambatan pada 60 km/jam"), Resistance(60))] }],
            Tables = [new(input.T("Gears", "Gigi"), [input.T("Gear", "Gigi"), input.T("Overall ratio", "Rasio total"), input.T("Speed at redline (km/h)", "Kecepatan di redline (km/jam)"), input.T("Peak force (N)", "Gaya puncak (N)"), input.T("Steepest grade (%)", "Tanjakan maksimum (%)")],
                [.. gears.Select(g => (IReadOnlyList<string>)[$"{g.Gear}", g.OverallRatio.F("0.00"), g.SpeedAtRedlineKph.F("0"), g.PeakTractiveForceN.F("0"), g.MaxGradePercent.F("0")])])],
        };
    }

    private static SampleOutput Charging(SampleInput input)
    {
        var vehicle = input.Vehicle; double charger = input.Number("charger"), from = input.Number("from"), to = input.Number("to"), temperature = input.Number("temperature");
        // <code charging>
        BatterySpec battery = vehicle.Battery!;
        ChargingSession session = ChargingSimulator.Run(battery, Power.FromKilowatts(charger), from / 100, to / 100, temperature);

        double losses = 1 - session.EnergyToBatteryKwh / session.EnergyFromGridKwh;
        // </code>
        double[] minutes = [.. session.Points.Select(p => p.Minutes)];
        return new()
        {
            Metrics = [new(input.T("Charging time", "Waktu pengisian"), session.Minutes.F("0"), input.T("min", "menit")), new(input.T("Average power", "Daya rata-rata"), session.AverageKw.F("0"), "kW"), new(input.T("Energy from the grid", "Energi dari jaringan"), session.EnergyFromGridKwh.F("0.0"), "kWh"), new(input.T("Losses", "Rugi-rugi"), (losses * 100).F("0"), "%"), new(input.T("Warmest", "Suhu tertinggi"), session.Points.Max(p => p.TemperatureC).F("0"), "°C")],
            Charts =
            [
                new(input.T("Power against state of charge", "Daya terhadap state of charge"), "SOC (%)", "kW", [new(input.T("Charging power", "Daya pengisian"), [.. session.Points.Select(p => p.Soc * 100)], [.. session.Points.Select(p => p.PowerKw)])]) { FromZero = true, References = [new(input.T("Charger limit", "Batas pengisi"), charger)] },
                new(input.T("State of charge over time", "State of charge terhadap waktu"), input.T("Time (min)", "Waktu (menit)"), "SOC (%)", [new("SOC", minutes, [.. session.Points.Select(p => p.Soc * 100)])]),
            ],
        };
    }

    private static SampleOutput Ageing(SampleInput input)
    {
        var vehicle = input.Vehicle; double temperature = input.Number("temperature"), annualKm = input.Number("annualKm"), fastShare = input.Number("fastShare");
        // <code battery-ageing>
        BatterySpec battery = vehicle.Battery!;
        DegradationModel model = DegradationModel.For(battery.Chemistry);
        double kwhPerKm = RoadLoad.Total(vehicle, vehicle.Mass.Curb.Kilograms + 150, 70 / 3.6) * 1000 / 3.6e6 / 0.85; // force x distance, with drive losses
        double cyclesPerYear = annualKm * kwhPerKm / battery.NominalEnergy().KilowattHours;

        double[] years = [.. Enumerable.Range(0, 61).Select(i => i * 0.25)];
        double[] health = [.. years.Select(y => model.StateOfHealth(y, y * cyclesPerYear, temperature, fastChargeShare: fastShare / 100) * 100)];
        // </code>
        double[] cool = [.. years.Select(y => model.StateOfHealth(y, y * cyclesPerYear, 20) * 100)];
        int end = Array.FindIndex(health, h => h < 80);
        return new()
        {
            Metrics = [new(input.T("Health after 8 years", "Kesehatan setelah 8 tahun"), health[32].F("0"), "%"), new(input.T("Reaches 80%", "Mencapai 80%"), end < 0 ? input.T("After more than 15 years", "Setelah lebih dari 15 tahun") : input.T($"After {years[end].F("0.#")} years", $"Setelah {years[end].F("0.#")} tahun")), new(input.T("Full cycles per year", "Siklus penuh per tahun"), cyclesPerYear.F("0")), new(input.T("Chemistry", "Kimia sel"), battery.Chemistry)],
            Charts = [new(input.T("State of health", "Kesehatan baterai"), input.T("Age (years)", "Usia (tahun)"), "%", [new(input.T("Your use", "Pemakaian Anda"), years, health), new(input.T("20 °C without fast charging", "20 °C tanpa pengisian cepat"), years, cool, Slot: 1)]) { References = [new(input.T("Common warranty limit", "Batas garansi umum"), 70)] }],
            Note = input.T("A semi-empirical model with typical values for the chemistry. Fit it to your own cell data before making warranty decisions.", "Model semi-empiris dengan nilai tipikal untuk kimia sel ini. Kalibrasi dengan data sel Anda sebelum memutuskan garansi."),
        };
    }

    private static SampleOutput SocEstimation(SampleInput input)
    {
        var vehicle = input.Vehicle; double initialError = input.Number("initialError"), bias = input.Number("bias");
        // <code soc-estimation>
        BatterySpec battery = vehicle.Battery!;
        var pack = new BatteryPack(battery, soc: 0.7);
        var filter = new SocEstimator(battery, initialSoc: 0.7 + initialError / 100);
        var random = new Random(3);
        double counted = 0.7 + initialError / 100; // plain current counting, for comparison
        double capacity = battery.CapacityAh() * 3600;
        List<double> minutes = [], truth = [], estimate = [], counting = [];

        for (int second = 0; second < 3600; second++)
        {
            double current = second % 120 < 80 ? battery.CapacityAh() * 0.6 : -battery.CapacityAh() * 0.2;
            pack.StepCurrent(current, dt: 1);
            double measured = current + bias, voltage = pack.State.Voltage + (random.NextDouble() - 0.5);
            filter.Update(measured, voltage, dt: 1);
            counted -= measured / capacity;
            if (second % 10 != 0) continue;
            minutes.Add(second / 60.0); truth.Add(pack.State.Soc * 100); estimate.Add(filter.Soc * 100); counting.Add(counted * 100);
        }
        // </code>
        return new()
        {
            Metrics = [new(input.T("Filter error at the end", "Kesalahan filter di akhir"), (estimate[^1] - truth[^1]).F("+0.0;-0.0;0.0"), "%"), new(input.T("Counting error at the end", "Kesalahan penghitungan arus di akhir"), (counting[^1] - truth[^1]).F("+0.0;-0.0;0.0"), "%"), new(input.T("Filter uncertainty", "Ketidakpastian filter"), (filter.StandardDeviation * 100).F("0.0"), "%")],
            Charts = [new(input.T("State of charge", "State of charge"), input.T("Time (min)", "Waktu (menit)"), "%", [new(input.T("True", "Sebenarnya"), minutes, truth), new("Kalman filter", minutes, estimate, Slot: 1), new(input.T("Current counting", "Penghitungan arus"), minutes, counting, Slot: 2)])],
        };
    }

    private static SampleOutput Motor(SampleInput input)
    {
        var vehicle = input.Vehicle; double share = input.Number("share");
        // <code motor>
        var drive = new ElectricDrive(vehicle.Motor!);
        double maxSpeed = vehicle.Motor!.MaxSpeed.RadiansPerSecond;
        double[] omega = [.. Enumerable.Range(1, 80).Select(i => maxSpeed * i / 80)];

        double[] peak = [.. omega.Select(drive.MaxTorque)];
        double[] efficiency = [.. omega.Select(w => drive.Efficiency(w, drive.MaxTorque(w) * share / 100) * 100)];
        // </code>
        double[] rpm = [.. omega.Select(w => w * 30 / Math.PI)];
        int best = Array.IndexOf(efficiency, efficiency.Max());
        return new()
        {
            Metrics = [new(input.T("Best efficiency at this load", "Efisiensi terbaik pada beban ini"), efficiency[best].F("0.0"), $"% @ {rpm[best].F("0")} rpm"), new(input.T("Base speed", "Kecepatan dasar"), (drive.BaseSpeed * 30 / Math.PI).F("0"), "rpm"), new(input.T("Peak torque", "Torsi puncak"), peak[0].F("0"), "Nm")],
            Charts =
            [
                new(input.T("Peak torque", "Torsi puncak"), input.T("Motor speed (rpm)", "Putaran motor (rpm)"), "Nm", [new(input.T("Torque", "Torsi"), rpm, peak)]) { FromZero = true },
                new(input.T($"Efficiency at {share.F("0")}% torque", $"Efisiensi pada torsi {share.F("0")}%"), input.T("Motor speed (rpm)", "Putaran motor (rpm)"), "%", [new(input.T("Efficiency", "Efisiensi"), rpm, efficiency)]),
            ],
        };
    }
}
