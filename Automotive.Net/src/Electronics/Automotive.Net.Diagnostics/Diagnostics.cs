using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Automotive.Net.Core;
using Automotive.Net.Core.Events;
using Automotive.Net.Ecu;

namespace Automotive.Net.Diagnostics;

public enum Severity { Info, Low, Medium, High, Critical }

/// <summary>What the knowledge base knows about a trouble code. The first cause is the most common.</summary>
/// <param name="ComponentId">Component the code points at; workshops use it to look up parts and labour.</param>
public sealed record DtcKnowledge(string Code, LocalizedText Title, Severity Severity, string ComponentId,
    IReadOnlyList<LocalizedText> Causes, IReadOnlyList<LocalizedText> Checks);

/// <summary>Trouble code knowledge base. Unknown codes still get a description from the SAE J2012 structure.</summary>
public sealed class DtcKnowledgeBase
{
    private readonly Dictionary<string, DtcKnowledge> _entries;

    public DtcKnowledgeBase(IEnumerable<DtcKnowledge> entries) => _entries = entries.ToDictionary(e => e.Code);

    /// <summary>The built-in generic codes.</summary>
    public static DtcKnowledgeBase Default { get; } = Load();

    public IReadOnlyCollection<DtcKnowledge> Entries => _entries.Values;
    public DtcKnowledge? Find(DtcCode code) => _entries.GetValueOrDefault(code.Code);

    /// <summary>Returns a copy with extra or replaced entries, for example manufacturer codes.</summary>
    public DtcKnowledgeBase With(params IEnumerable<DtcKnowledge> entries)
    {
        var merged = new Dictionary<string, DtcKnowledge>(_entries);
        foreach (var e in entries) merged[e.Code] = e;
        return new(merged.Values);
    }

    public DtcKnowledge Describe(DtcCode code)
    {
        if (Find(code) is { } known) return known;
        var area = code.System switch
        {
            'P' => new LocalizedText("powertrain", "powertrain"),
            'C' => new("chassis", "sasis"),
            'B' => new("body", "bodi"),
            _ => new("network", "jaringan"),
        };
        var title = code.IsManufacturerSpecific
            ? new LocalizedText($"Manufacturer-specific {area.En} code", $"Kode {area.Id} khusus pabrikan")
            : new($"Unlisted {area.En} code", $"Kode {area.Id} belum terdaftar");
        return new(code.Code, title, Severity.Medium, "unknown", [], [new("Look the code up in the manufacturer's service information.", "Cari kode ini di informasi servis pabrikan.")]);
    }

    private static DtcKnowledgeBase Load()
    {
        using var stream = typeof(DtcKnowledgeBase).Assembly.GetManifestResourceStream("Automotive.Net.Diagnostics.Data.dtc.json")!;
        var rows = JsonSerializer.Deserialize<Row[]>(stream, AutomotiveJson.Options)!;
        return new(rows.Select(r => new DtcKnowledge(r.Code, Text(r.Title), r.Severity, r.Component, [.. r.Causes.Select(Text)], [.. r.Checks.Select(Text)])));

        static LocalizedText Text(string s) => s.Split('|') is [var en, var id] ? new(en, id) : throw new FormatException($"Expected 'English|Indonesian': {s}");
    }

    private sealed record Row(string Code, string Title, Severity Severity, string Component, string[] Causes, string[] Checks);
}

/// <summary>A live value read during a session.</summary>
public sealed record LiveReading(LiveValue Value, double Reading)
{
    public bool IsNormal => Value.Describe() is var d && Reading >= d.NormalMin && Reading <= d.NormalMax;
}

/// <summary>What to do about a finding.</summary>
public sealed record ServiceRecommendation(string ComponentId, LocalizedText Action, Severity Priority, IReadOnlyList<string> Codes);

/// <summary>Complete result of one diagnostic session.</summary>
public sealed record DiagnosticSession : IEntity
{
    public required string Id { get; init; }
    public required string VehicleId { get; init; }
    public required string Vin { get; init; }
    public required OperationContext Context { get; init; }
    public required DateTimeOffset StartedAt { get; init; }
    public required string Link { get; init; }
    public double OdometerKm { get; init; }
    public IReadOnlyList<EcuInfo> Ecus { get; init; } = [];
    public IReadOnlyList<TroubleCode> Codes { get; init; } = [];
    public IReadOnlyList<LiveReading> LiveData { get; init; } = [];
    public double HealthScore { get; init; }
    public IReadOnlyList<ServiceRecommendation> Recommendations { get; init; } = [];
}

/// <summary>Vehicle health from 0 (do not drive) to 100 (no findings).</summary>
public static class HealthScorer
{
    public static double Score(IReadOnlyList<TroubleCode> codes, IReadOnlyList<LiveReading> live, DtcKnowledgeBase knowledge)
    {
        // Findings multiply, so many small faults lower the score without pushing it below zero.
        double score = 100;
        foreach (var c in codes)
        {
            double weight = knowledge.Describe(c.Code).Severity switch { Severity.Critical => 0.55, Severity.High => 0.32, Severity.Medium => 0.18, Severity.Low => 0.08, _ => 0.02 };
            score *= 1 - weight * (c.State == DtcState.Pending ? 0.4 : 1);
        }
        foreach (var r in live) if (!r.IsNormal) score *= 0.93;
        return Math.Round(score, 1);
    }
}

/// <summary>Turns codes and abnormal values into prioritised work.</summary>
public static class RecommendationEngine
{
    public static IReadOnlyList<ServiceRecommendation> Recommend(IReadOnlyList<TroubleCode> codes, IReadOnlyList<LiveReading> live, DtcKnowledgeBase knowledge)
    {
        var result = codes
            .Select(c => (c, k: knowledge.Describe(c.Code)))
            .GroupBy(x => x.k.ComponentId)
            .Select(g =>
            {
                var lead = g.OrderByDescending(x => x.k.Severity).ThenBy(x => x.c.State == DtcState.Pending).First().k;
                var action = lead.Checks.Count > 0 ? lead.Checks[0] : lead.Title;
                return new ServiceRecommendation(g.Key, action, g.Max(x => x.c.State == DtcState.Pending ? (Severity)Math.Min((int)x.k.Severity, (int)Severity.Medium) : x.k.Severity), [.. g.Select(x => x.c.Code.Code).Order()]);
            }).ToList();
        foreach (var r in live.Where(r => !r.IsNormal))
        {
            var (component, action) = r.Value switch
            {
                LiveValue.CoolantTemperature or LiveValue.OilTemperature => ("cooling", new LocalizedText("Inspect the cooling system: coolant level, fan, thermostat and pump.", "Periksa sistem pendingin: level coolant, kipas, termostat, dan pompa.")),
                LiveValue.ModuleVoltage => ("charging", new("Test the battery and alternator output.", "Uji aki dan keluaran alternator.")),
                LiveValue.FuelLevel => ("fuel", new("Refuel.", "Isi bahan bakar.")),
                _ => ("engine", new($"Check why {r.Value.Describe().Name.En.ToLowerInvariant()} is outside its normal range.", $"Periksa penyebab {r.Value.Describe().Name.Id.ToLowerInvariant()} di luar rentang normal.")),
            };
            if (result.All(x => x.ComponentId != component))
                result.Add(new(component, action, r.Value == LiveValue.FuelLevel ? Severity.Info : Severity.Medium, []));
        }
        return [.. result.OrderByDescending(r => r.Priority).ThenBy(r => r.ComponentId, StringComparer.Ordinal)];
    }
}

/// <summary>Runs diagnostic workflows over any <see cref="IDiagnosticLink"/>, with permission checks and an audit trail.</summary>
public sealed class DiagnosticService(DtcKnowledgeBase? knowledge = null, IEventBus? events = null, ISafetyPolicy? policy = null, IAuditTrail? audit = null)
{
    private readonly ISafetyPolicy _policy = policy ?? DefaultSafetyPolicy.Instance;

    public DtcKnowledgeBase Knowledge { get; } = knowledge ?? DtcKnowledgeBase.Default;

    /// <summary>Scans the vehicle: identification, ECUs, trouble codes and live data. Never writes to the vehicle.</summary>
    public async Task<DiagnosticSession> ScanAsync(IDiagnosticLink link, OperationContext context, string vehicleId, double odometerKm = 0, CancellationToken cancellationToken = default)
    {
        Guard(link, context);
        _policy.Demand(context, VehicleAction.Read, vehicleId, audit);
        var started = DateTimeOffset.UtcNow;
        await link.ConnectAsync(cancellationToken).ConfigureAwait(false);
        string vin = await link.ReadVinAsync(cancellationToken).ConfigureAwait(false);
        var ecus = await link.DiscoverAsync(cancellationToken).ConfigureAwait(false);
        var codes = await link.ReadTroubleCodesAsync(cancellationToken).ConfigureAwait(false);
        var live = new List<LiveReading>();
        foreach (var value in await link.SupportedLiveValuesAsync(cancellationToken).ConfigureAwait(false))
            live.Add(new(value, await link.ReadLiveValueAsync(value, cancellationToken).ConfigureAwait(false)));

        var session = new DiagnosticSession
        {
            Id = $"DS-{Guid.CreateVersion7():N}", VehicleId = vehicleId, Vin = vin, Context = context, StartedAt = started, Link = link.Description, OdometerKm = odometerKm,
            Ecus = ecus, Codes = [.. codes.OrderBy(c => c.Code)], LiveData = live,
            HealthScore = HealthScorer.Score(codes, live, Knowledge), Recommendations = RecommendationEngine.Recommend(codes, live, Knowledge),
        };
        if (events is not null)
            await events.PublishAsync(new DiagnosticSessionCompleted(session.Id, vehicleId, session.HealthScore, [.. session.Codes.Select(c => c.Code.Code)]), cancellationToken).ConfigureAwait(false);
        return session;
    }

    /// <summary>Clears trouble codes when the operation mode and authorization allow it.</summary>
    public async Task ClearCodesAsync(IDiagnosticLink link, OperationContext context, string vehicleId, CancellationToken cancellationToken = default)
    {
        Guard(link, context);
        _policy.Demand(context, VehicleAction.ClearCodes, vehicleId, audit);
        await link.ConnectAsync(cancellationToken).ConfigureAwait(false);
        await link.ClearTroubleCodesAsync(cancellationToken).ConfigureAwait(false);
    }

    // Simulation mode allows everything, so it must never be used on a link to a real vehicle.
    private static void Guard(IDiagnosticLink link, OperationContext context)
    {
        if (context.Mode == OperationMode.Simulation && !link.IsSimulated)
            throw new OperationNotPermittedException(VehicleAction.Read, context.Mode, "simulation mode cannot be used with a physical vehicle.");
    }
}

/// <summary>Change between two sessions of the same vehicle.</summary>
public sealed record SessionComparison(IReadOnlyList<DtcCode> Resolved, IReadOnlyList<DtcCode> New, IReadOnlyList<DtcCode> Persistent, double HealthChange)
{
    public static SessionComparison Compare(DiagnosticSession before, DiagnosticSession after)
    {
        if (before.Vin != after.Vin) throw new ArgumentException("The sessions belong to different vehicles.");
        var (a, b) = (before.Codes.Select(c => c.Code).ToHashSet(), after.Codes.Select(c => c.Code).ToHashSet());
        return new([.. a.Except(b).Order()], [.. b.Except(a).Order()], [.. a.Intersect(b).Order()], Math.Round(after.HealthScore - before.HealthScore, 1));
    }
}

/// <summary>Bilingual session reports.</summary>
public static class DiagnosticReport
{
    public static string ToMarkdown(DiagnosticSession s, DtcKnowledgeBase? knowledge = null, string language = "en")
    {
        var kb = knowledge ?? DtcKnowledgeBase.Default;
        string T(string en, string id) => language == "id" ? id : en;
        var b = new StringBuilder();
        void Line(FormattableString f) => b.Append(FormattableString.Invariant(f)).Append('\n');
        Line($"# {T("Vehicle diagnostic report", "Laporan diagnostik kendaraan")}\n");
        Line($"| | |\n|---|---|");
        Line($"| VIN | {s.Vin} |");
        Line($"| {T("Date", "Tanggal")} | {s.StartedAt:yyyy-MM-dd HH:mm} UTC |");
        Line($"| {T("Odometer", "Odometer")} | {s.OdometerKm:N0} km |");
        Line($"| {T("Technician", "Teknisi")} | {s.Context.Actor} |");
        Line($"| {T("Mode", "Mode")} | {s.Context.Mode} |");
        Line($"| {T("Health score", "Skor kesehatan")} | **{s.HealthScore:0.0} / 100** |\n");
        Line($"## {T("Trouble codes", "Kode gangguan")}\n");
        if (s.Codes.Count == 0) Line($"{T("No trouble codes.", "Tidak ada kode gangguan.")}\n");
        else
        {
            Line($"| {T("Code", "Kode")} | {T("Description", "Deskripsi")} | {T("State", "Status")} | {T("Severity", "Tingkat")} | ECU |\n|---|---|---|---|---|");
            foreach (var c in s.Codes)
            {
                var k = kb.Describe(c.Code);
                Line($"| {c.Code} | {k.Title.Get(language)} | {c.State} | {k.Severity} | {c.Ecu} |");
            }
            Line($"");
        }
        Line($"## {T("Recommendations", "Rekomendasi")}\n");
        if (s.Recommendations.Count == 0) Line($"{T("No action needed.", "Tidak perlu tindakan.")}");
        int i = 1;
        foreach (var r in s.Recommendations) Line($"{i++}. **{r.Priority}** – {r.Action.Get(language)}{(r.Codes.Count > 0 ? $" ({string.Join(", ", r.Codes)})" : "")}");
        Line($"\n## {T("Live data", "Data langsung")}\n");
        Line($"| {T("Value", "Nilai")} | {T("Reading", "Bacaan")} | {T("Normal range", "Rentang normal")} | |\n|---|---|---|---|");
        foreach (var r in s.LiveData)
        {
            var d = r.Value.Describe();
            Line($"| {d.Name.Get(language)} | {r.Reading:0.##} {d.Unit} | {d.NormalMin:0.#} – {d.NormalMax:0.#} | {(r.IsNormal ? "OK" : T("CHECK", "PERIKSA"))} |");
        }
        Line($"\n{T("Recommendations support, and do not replace, inspection by a qualified technician.", "Rekomendasi ini mendukung, bukan menggantikan, pemeriksaan oleh teknisi yang kompeten.")}");
        Line($"\n_{(language == "id" ? AutomotiveNet.CreditsId : AutomotiveNet.Credits)}_");
        return b.ToString();
    }

    /// <summary>A self-contained printable HTML page.</summary>
    public static string ToHtml(DiagnosticSession s, DtcKnowledgeBase? knowledge = null, string language = "en")
    {
        var kb = knowledge ?? DtcKnowledgeBase.Default;
        string T(string en, string id) => language == "id" ? id : en;
        static string E(string text) => WebUtility.HtmlEncode(text);
        string score = s.HealthScore.ToString("0", CultureInfo.InvariantCulture), color = s.HealthScore >= 80 ? "#1a7f4e" : s.HealthScore >= 50 ? "#b26a00" : "#b3261e";
        var codes = string.Concat(s.Codes.Select(c => kb.Describe(c.Code) is var k ? $"<tr><td><b>{c.Code}</b></td><td>{E(k.Title.Get(language))}</td><td>{c.State}</td><td>{k.Severity}</td></tr>" : ""));
        var work = string.Concat(s.Recommendations.Select(r => $"<li><b>{r.Priority}</b> {E(r.Action.Get(language))} {string.Join(", ", r.Codes)}</li>"));
        var live = string.Concat(s.LiveData.Select(r => r.Value.Describe() is var d ? $"<tr{(r.IsNormal ? "" : " class=bad")}><td>{E(d.Name.Get(language))}</td><td>{r.Reading.ToString("0.##", CultureInfo.InvariantCulture)} {d.Unit}</td></tr>" : ""));
        return $$"""
            <!DOCTYPE html><html lang="{{language}}"><meta charset="utf-8"><title>{{E(s.Vin)}}</title>
            <style>body{font:15px/1.5 system-ui,sans-serif;max-width:760px;margin:40px auto;color:#16202a;padding:0 20px}table{border-collapse:collapse;width:100%}
            td,th{padding:6px 8px;border-bottom:1px solid #dde3e8;text-align:left}.score{font-size:56px;font-weight:700;color:{{color}}}.bad td{color:#b3261e;font-weight:600}h2{margin-top:32px}</style>
            <h1>{{T("Vehicle diagnostic report", "Laporan diagnostik kendaraan")}}</h1><p>VIN {{E(s.Vin)}} · {{s.StartedAt:yyyy-MM-dd HH:mm}} UTC · {{E(s.Context.Actor)}}</p>
            <div class="score">{{score}}<small style="font-size:18px"> / 100</small></div>
            <h2>{{T("Trouble codes", "Kode gangguan")}}</h2><table>{{codes}}</table>
            <h2>{{T("Recommendations", "Rekomendasi")}}</h2><ol>{{work}}</ol>
            <h2>{{T("Live data", "Data langsung")}}</h2><table>{{live}}</table>
            <p><small>{{(language == "id" ? AutomotiveNet.CreditsId : AutomotiveNet.Credits)}}</small></p></html>
            """;
    }
}
