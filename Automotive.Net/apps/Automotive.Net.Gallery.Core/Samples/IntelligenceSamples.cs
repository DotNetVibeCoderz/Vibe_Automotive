using Automotive.Net.AI;
using Automotive.Net.AI.Forecasting;
using Automotive.Net.AI.RL;
using Automotive.Net.AI.Vision;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Signals;
using Automotive.Net.Visualization;
using static Automotive.Net.Gallery.Samples.Shared;

namespace Automotive.Net.Gallery.Samples;

internal static class IntelligenceSamples
{
    public static IEnumerable<GallerySample> All =>
    [
        new("surface-inspection", Workspace.Ai, L("Inspect a painted panel", "Periksa panel cat"),
            L("Finds scratches, pits and stains on a panel image and compares them with the truth.", "Menemukan goresan, lubang kecil, dan noda pada citra panel, lalu membandingkannya dengan data sebenarnya."),
            [new NumberParameter("defects", L("Defects", "Jumlah cacat"), 0, 12, 1, 5), new NumberParameter("noise", L("Camera noise", "Derau kamera"), 0, 10, 0.5, 2.5), new NumberParameter("seed", L("Panel", "Panel"), 1, 50, 1, 1)], Sync(Inspect)),
        new("predictive-maintenance", Workspace.Ai, L("When to replace a part", "Kapan mengganti komponen"),
            L("Fits a Weibull life model to failures and survivors, then finds the cheapest replacement interval.", "Mencocokkan model umur Weibull pada data rusak dan yang masih bertahan, lalu mencari interval penggantian termurah."),
            [new NumberParameter("ratio", L("Breakdown cost against planned cost", "Biaya mogok dibanding biaya terencana"), 1.5, 15, 0.5, 6), new NumberParameter("age", L("Current distance", "Jarak tempuh saat ini"), 0, 120000, 5000, 50000, "km")], Sync(Weibull)),
        new("anomalies", Workspace.Ai, L("Find anomalies in a signal", "Temukan anomali pada sinyal"),
            L("Marks unusual stretches of coolant temperature without a fixed limit.", "Menandai bagian suhu pendingin yang tidak wajar tanpa batas tetap."),
            [new NumberParameter("bump", L("Size of the disturbance", "Besar gangguan"), 0, 15, 0.5, 5, "°C"), new NumberParameter("threshold", L("Threshold", "Ambang"), 3, 12, 0.5, 6)], Sync(Anomalies)),
        new("demand-forecast", Workspace.Ai, L("Forecast demand", "Ramalkan permintaan"),
            L("Tests several methods on past sales, picks the best and shows its uncertainty.", "Menguji beberapa metode pada penjualan lampau, memilih yang terbaik, dan menampilkan ketidakpastiannya."),
            [new NumberParameter("horizon", L("Months ahead", "Bulan ke depan"), 1, 12, 1, 6), new NumberParameter("season", L("Seasonal swing", "Ayunan musiman"), 0, 80, 5, 40), new NumberParameter("noise", L("Random variation", "Variasi acak"), 0, 60, 5, 15)], Sync(Forecasting)),
        new("safe-control", Workspace.Ai, L("Safe eco-driving policy", "Kebijakan eco-driving yang aman"),
            L("A supervisor checks each decision of a driving policy and stops it from running red lights.", "Supervisor memeriksa setiap keputusan kebijakan berkendara dan mencegahnya menerobos lampu merah."),
            [new ChoiceParameter("policy", L("Policy", "Kebijakan"), [("eager", L("Always accelerate", "Selalu berakselerasi")), ("random", L("Random", "Acak")), ("rules", L("Rule-based", "Berbasis aturan"))], "eager")], Sync(SafeControl)),
        new("diagnostic-assistant", Workspace.Ai, L("Diagnostic assistant", "Asisten diagnostik"),
            L("Ranks likely causes with evidence and checks. Runs offline here; a language model can be plugged in.", "Mengurutkan kemungkinan penyebab beserta bukti dan pemeriksaannya. Di sini berjalan offline; model bahasa dapat dipasang."),
            [OperationsSamples.Fault], Assistant),
        new("similar-repairs", Workspace.Ai, L("Find similar repairs", "Cari perbaikan serupa"),
            L("Compares a new complaint with solved cases by spelling, offline.", "Membandingkan keluhan baru dengan kasus yang sudah selesai menurut ejaan, tanpa internet."),
            [new ChoiceParameter("complaint", L("New complaint", "Keluhan baru"), [("engine", L("The engine is shaking", "Mesinnya bergetar")), ("brakes", L("Squeaking when I brake", "Berdecit waktu mengerem")), ("heat", L("Temperature warning uphill", "Peringatan suhu di tanjakan"))], "engine")], Sync(Similar)),
    ];

    private static SampleOutput Similar(SampleInput input)
    {
        string complaint = input["complaint"], language = input.Language;
        // <code similar-repairs>
        string text = (complaint, language) switch
        {
            ("brakes", "id") => "Berdecit waktu mengerem", ("heat", "id") => "Peringatan suhu di tanjakan", (_, "id") => "Mesinnya bergetar",
            ("brakes", _) => "Squeaking when I brake", ("heat", _) => "Temperature warning uphill", _ => "The engine is shaking",
        };
        RepairCase[] solved = language == "id"
            ? [new("WO-17", "Mesin bergetar saat langsam", "Ganti koil silinder 1"), new("WO-23", "Rem berdecit saat mengerem pelan", "Ganti kampas rem depan"), new("WO-31", "Suhu mesin naik di tanjakan", "Ganti termostat"), new("WO-42", "Lampu aki menyala", "Ganti alternator"), new("WO-55", "Setir bergetar pada 90 km/jam", "Setel keseimbangan roda")]
            : [new("WO-17", "Engine shakes at idle", "Replaced ignition coil 1"), new("WO-23", "Brakes squeak when braking slowly", "Replaced front brake pads"), new("WO-31", "Engine temperature rises uphill", "Replaced thermostat"), new("WO-42", "Battery light is on", "Replaced alternator"), new("WO-55", "Steering wheel shakes at 90 km/h", "Balanced the wheels")];
        var search = new CaseSearch();       // pass a SentenceEmbedder to compare meaning instead of spelling
        foreach (RepairCase repair in solved) search.Add(repair);

        IReadOnlyList<CaseMatch> matches = search.Find(text, count: 5);
        // </code>
        return new()
        {
            Metrics = [new(input.T("Best match", "Paling cocok"), matches[0].Case.Id), new(input.T("Similarity", "Kemiripan"), (100 * matches[0].Similarity).F("0"), "%")],
            Charts = [new(input.T("Similarity to earlier repairs", "Kemiripan dengan perbaikan lama"), "", "%", [new(input.T("Similarity", "Kemiripan"), [.. matches.Select((_, i) => (double)i)], [.. matches.Select(m => 100 * m.Similarity)], SeriesKind.Bar)]) { Categories = [.. matches.Select(m => m.Case.Id)], FromZero = true }],
            Tables = [new(input.T("Earlier repairs", "Perbaikan lama"), [input.T("Order", "Perintah"), input.T("Complaint", "Keluhan"), input.T("Solution", "Penyelesaian")], [.. matches.Select(m => (IReadOnlyList<string>)[m.Case.Id, m.Case.Complaint, m.Case.Resolution])])],
            Note = input.T("Spelling does not know synonyms. Show the results as suggestions.", "Ejaan tidak mengenal sinonim. Tampilkan hasilnya sebagai saran."),
        };
    }

    private static SampleOutput Inspect(SampleInput input)
    {
        int defects = input.Integer("defects"), seed = input.Integer("seed"); double noise = input.Number("noise");
        // <code surface-inspection>
        var (image, truth) = SyntheticPanel.Create(defects: defects, noise: noise, seed: seed);

        IReadOnlyList<Defect> found = new SurfaceInspector().Detect(image);
        DetectionScore score = DetectionScore.Compare(found, truth);
        // </code>
        string Kind(DefectKind k) => k switch { DefectKind.Scratch => input.T("Scratch", "Goresan"), DefectKind.Pit => input.T("Pit", "Lubang kecil"), _ => input.T("Stain", "Noda") };
        return new()
        {
            Image = new(input.T("Panel with the detected defects outlined", "Panel dengan cacat terdeteksi ditandai"), PngImage.Encode(image.Pixels, image.Width, image.Height, 1), image.Width, image.Height, [.. found.Select(d => new ImageMark(Kind(d.Kind), d.X, d.Y, d.Width, d.Height))]),
            Metrics = [new(input.T("Found", "Ditemukan"), $"{score.TruePositives} / {truth.Count}"), new(input.T("False alarms", "Alarm palsu"), $"{score.FalsePositives}"), new(input.T("Decision", "Keputusan"), found.Count is 0 ? input.T("Accept", "Terima") : input.T("Rework", "Perbaiki"))],
            Tables = [new(input.T("Defects", "Cacat"), [input.T("Type", "Jenis"), input.T("Position (px)", "Posisi (px)"), input.T("Area (px)", "Luas (px)"), input.T("Strength", "Kekuatan")], [.. found.OrderByDescending(d => d.Score).Select(d => (IReadOnlyList<string>)[Kind(d.Kind), $"{d.X}, {d.Y}", $"{d.AreaPixels}", d.Score.F("0.0")])])],
            Note = input.T("The panel image is synthetic. Validate the detector on your own parts and lighting.", "Citra panel bersifat sintetis. Validasi detektor pada komponen dan pencahayaan Anda sendiri."),
        };
    }

    private static SampleOutput Weibull(SampleInput input)
    {
        double ratio = input.Number("ratio"), age = input.Number("age");
        // <code predictive-maintenance>
        var random = new Random(5);
        var truth = new WeibullModel(Shape: 2.8, Scale: 95_000);
        LifeObservation[] field = [.. Enumerable.Range(0, 200).Select(_ =>
        {
            double life = truth.LifeAt(random.NextDouble()), driven = 30_000 + random.NextDouble() * 90_000;
            return life <= driven ? new LifeObservation(life, Failed: true) : new LifeObservation(driven, Failed: false);
        })];

        WeibullModel model = WeibullModel.Fit(field);
        double interval = model.OptimalReplacement(plannedCost: 1, failureCost: ratio);
        double risk = model.FailureProbability(usage: age, horizon: 10_000);
        // </code>
        double[] km = Range(0, 160_000, 120);
        return new()
        {
            Metrics = [new(input.T("Replace every", "Ganti setiap"), interval.F("0"), "km"), new(input.T("Failure risk in the next 10,000 km", "Risiko rusak dalam 10.000 km berikutnya"), (risk * 100).F("0.0"), "%"), new(input.T("Median life", "Umur median"), model.LifeAt(0.5).F("0"), "km"), new(input.T("Failures in the data", "Kerusakan dalam data"), $"{field.Count(o => o.Failed)} / {field.Length}"), new(input.T("Fitted shape", "Shape hasil pencocokan"), model.Shape.F("0.00"))],
            Charts = [new(input.T("Share of parts still working", "Porsi komponen yang masih berfungsi"), input.T("Distance (1000 km)", "Jarak (1000 km)"), "%", [new(input.T("Reliability", "Keandalan"), [.. km.Select(k => k / 1000)], [.. km.Select(k => model.Reliability(k) * 100)])]) { References = [new(input.T("Replace", "Ganti"), interval / 1000, true)], FromZero = true }],
            Note = input.T("Simulated field data.", "Data lapangan simulasi."),
        };
    }

    private static SampleOutput Anomalies(SampleInput input)
    {
        double bump = input.Number("bump"), threshold = input.Number("threshold");
        // <code anomalies>
        var random = new Random(8);
        var coolant = new TimeSeries(new SignalDefinition("coolant", "°C"));
        for (int t = 0; t < 1200; t++)
        {
            double disturbance = t is >= 700 and < 740 ? bump : 0;
            coolant.Append(t, 90 + 1.5 * Math.Sin(t / 90.0) + random.NextDouble() + disturbance);
        }

        IReadOnlyList<Anomaly> anomalies = AnomalyDetector.Detect(coolant, window: 60, threshold);
        // </code>
        double[] ax = [.. anomalies.SelectMany(a => Enumerable.Range((int)a.Start, (int)(a.End - a.Start) + 1)).Select(t => (double)t)];
        return new()
        {
            Metrics = [new(input.T("Anomalies", "Anomali"), $"{anomalies.Count}"), new(input.T("Strongest score", "Skor terkuat"), anomalies.Count is 0 ? "-" : anomalies.Max(a => a.PeakScore).F("0.0"))],
            Charts = [new(input.T("Coolant temperature", "Suhu pendingin"), input.T("Time (s)", "Waktu (s)"), "°C", [ChartSeries.From(coolant, input.T("Measured", "Terukur")), .. ax.Length > 0 ? [new ChartSeries(input.T("Anomaly", "Anomali"), ax, [.. ax.Select(coolant.At)], SeriesKind.Scatter, 1)] : Array.Empty<ChartSeries>()])],
            Tables = anomalies.Count is 0 ? [] : [new(input.T("Anomalies", "Anomali"), [input.T("From (s)", "Dari (s)"), input.T("To (s)", "Sampai (s)"), input.T("Peak (°C)", "Puncak (°C)"), input.T("Score", "Skor")], [.. anomalies.Select(a => (IReadOnlyList<string>)[a.Start.F("0"), a.End.F("0"), a.PeakValue.F("0.0"), a.PeakScore.F("0.0")])])],
        };
    }

    private static SampleOutput Forecasting(SampleInput input)
    {
        int horizon = input.Integer("horizon"); double season = input.Number("season"), noise = input.Number("noise");
        // <code demand-forecast>
        var random = new Random(6);
        double[] sales = [.. Enumerable.Range(0, 72).Select(month =>
            200 + 1.4 * month + season * Math.Sin(month * Math.PI / 6) + noise * (random.NextDouble() - 0.5) * 2)];

        var (forecast, scores) = Backtest.Best(sales, horizon);
        // </code>
        double[] future = Range(72, 72 + horizon - 1 + (horizon == 1 ? 1e-9 : 0), Math.Max(2, horizon))[..horizon];
        double[] link = [71, .. future];
        return new()
        {
            Metrics = [new(input.T("Best method", "Metode terbaik"), forecast.Method), new(input.T("Typical error", "Kesalahan tipikal"), (scores[0].Wape * 100).F("0.0"), "%"), new(input.T("Next month", "Bulan depan"), forecast.Values[0].F("0"), input.T("units", "unit")), new(input.T("Range hit rate", "Ketepatan rentang"), (scores[0].Coverage * 100).F("0"), "%")],
            Charts = [new(input.T("Monthly sales", "Penjualan bulanan"), input.T("Month", "Bulan"), "Unit", [new(input.T("Likely range", "Rentang kemungkinan"), link, [sales[^1], .. forecast.Lower], SeriesKind.Band, 1, [sales[^1], .. forecast.Upper]), new(input.T("History", "Riwayat"), Range(0, 71, 72), sales), new(input.T("Forecast", "Ramalan"), link, [sales[^1], .. forecast.Values], Slot: 1)])],
            Tables = [new(input.T("Methods tested on past data", "Metode yang diuji pada data lampau"), [input.T("Method", "Metode"), input.T("Mean error", "Kesalahan rata-rata"), "WAPE", "MASE"], [.. scores.Select(s => (IReadOnlyList<string>)[s.Method, s.MeanAbsoluteError.F("0.0"), (s.Wape * 100).F("0.0") + "%", s.Mase.F("0.00")])])],
            Note = input.T("Simulated sales. MASE below 1 means better than repeating last year.", "Penjualan simulasi. MASE di bawah 1 berarti lebih baik daripada mengulang tahun lalu."),
        };
    }

    private static SampleOutput SafeControl(SampleInput input)
    {
        string policy = input["policy"];
        // <code safe-control>
        var environment = new EcoDrivingEnvironment();
        var random = new Random(1);
        IPolicy proposed = policy switch
        {
            "eager" => new RulePolicy(_ => 4),
            "random" => new RulePolicy(_ => random.Next(5)),
            _ => EcoDrivingEnvironment.Baseline,
        };
        var guarded = new SafetySupervisor(proposed, EcoDrivingEnvironment.Baseline, environment.Actions.Count, SafetySupervisor.EcoDrivingRules, maxConsecutive: int.MaxValue);

        PolicyReport alone = PolicyEvaluation.Run(environment, proposed);
        PolicyReport supervised = PolicyEvaluation.Run(environment, guarded);
        // </code>
        const string red = "Red lights run";
        string Label(string k) => input.Language != "id" ? k : k switch { red => "Lampu merah diterobos", "Time (s)" => "Waktu (s)", _ => k.Replace("Energy", "Energi").Replace("Consumption", "Konsumsi").Replace("Distance", "Jarak") };
        return new()
        {
            Metrics = [new(input.T("Red lights run alone", "Terobosan tanpa supervisor"), alone.MeanResults[red].F("0.0"), input.T("per trip", "per perjalanan")), new(input.T("With supervisor", "Dengan supervisor"), supervised.MeanResults[red].F("0.0"), input.T("per trip", "per perjalanan")), new(input.T("Decisions replaced", "Keputusan diganti"), (100.0 * guarded.InterventionCount / guarded.Decisions).F("0.0"), "%")],
            Charts = [new(input.T("Red lights run per trip", "Lampu merah diterobos per perjalanan"), "", input.T("Mean of 20 trips", "Rata-rata 20 perjalanan"), [new(input.T("Red lights", "Lampu merah"), [0, 1], [alone.MeanResults[red], supervised.MeanResults[red]], SeriesKind.Bar)]) { Categories = [input.T("Policy alone", "Kebijakan saja"), input.T("With supervisor", "Dengan supervisor")], FromZero = true }],
            Tables = [new(input.T("Mean of 20 trips", "Rata-rata 20 perjalanan"), [input.T("Result", "Hasil"), input.T("Policy alone", "Kebijakan saja"), input.T("With supervisor", "Dengan supervisor")], [.. alone.MeanResults.Keys.Select(k => (IReadOnlyList<string>)[Label(k), alone.MeanResults[k].F(), supervised.MeanResults[k].F()])])],
            Note = input.T("The RLNet adapter trains policies for this environment. Any learned policy must pass the same supervisor.", "Adapter RLNet melatih kebijakan untuk lingkungan ini. Setiap kebijakan hasil belajar wajib melewati supervisor yang sama."),
        };
    }

    private static async Task<SampleOutput> Assistant(SampleInput input, CancellationToken cancellationToken)
    {
        var fault = input.Choice<VirtualFault>("fault"); string language = input.Language;
        // <code diagnostic-assistant>
        await using var link = new SimulatedDiagnosticLink(new VirtualVehicle(Vin.Create("MHK", "GR15S", 2026, "J000123")).Inject(fault));
        DiagnosticSession session = await new DiagnosticService().ScanAsync(link, OperationContext.Simulated(), "V-1");

        // Offline: uses the built-in knowledge base. Pass an ILanguageModel to the constructor to ask a model.
        var assistant = new DiagnosticAssistant();
        DiagnosticAdvice advice = await assistant.ExplainAsync(session, complaint: "Engine shakes when idling");
        // </code>
        if (language != "en") advice = await assistant.ExplainAsync(session, language: language, cancellationToken: cancellationToken);
        return new()
        {
            Metrics = [new(input.T("Safe to drive", "Aman dikendarai"), advice.SafeToDrive ? input.T("Yes", "Ya") : input.T("No", "Tidak")), new(input.T("Likely causes", "Kemungkinan penyebab"), $"{advice.Hypotheses.Count}"), new(input.T("Source", "Sumber"), advice.Source == "knowledge base" ? input.T("Knowledge base", "Basis pengetahuan") : advice.Source)],
            Tables = [new(input.T("Likely causes", "Kemungkinan penyebab"), [input.T("Cause", "Penyebab"), input.T("Confidence", "Keyakinan"), input.T("Evidence", "Bukti"), input.T("Checks", "Pemeriksaan")], [.. advice.Hypotheses.Select(h => (IReadOnlyList<string>)[h.Cause, (h.Confidence * 100).F("0") + "%", string.Join(", ", h.Evidence), string.Join("; ", h.Checks)])])],
            Note = advice.Summary + " " + input.T(DiagnosticAdvice.Disclaimer, "Hanya rekomendasi. Teknisi yang kompeten harus memastikan penyebabnya sebelum perbaikan."),
        };
    }
}
