using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;

namespace Automotive.Net.AI;

/// <summary>A possible cause with the evidence behind it.</summary>
/// <param name="Confidence">0 to 1. An estimate for ordering the checks, not a measured probability.</param>
/// <param name="Evidence">Codes and readings from the session that support the cause.</param>
public sealed record Hypothesis(string Cause, double Confidence, IReadOnlyList<string> Evidence, IReadOnlyList<string> Checks);

/// <summary>Advice for a technician. It never triggers an action on a vehicle.</summary>
/// <param name="Source">Model name, or "knowledge base" for the offline path.</param>
/// <param name="Warnings">Problems found when the answer was checked against the session.</param>
public sealed record DiagnosticAdvice(string Summary, IReadOnlyList<Hypothesis> Hypotheses, bool SafeToDrive, string Source, IReadOnlyList<string> Warnings)
{
    public const string Disclaimer = "Recommendation only. A qualified technician must confirm the cause before any repair.";
}

/// <summary>
/// Explains a diagnostic session. Works offline from the knowledge base; with a language model it adds reasoning
/// across symptoms, and every code and reading the model cites is checked against the session.
/// </summary>
public sealed class DiagnosticAssistant(ILanguageModel? model = null, DtcKnowledgeBase? knowledge = null)
{
    private readonly DtcKnowledgeBase _knowledge = knowledge ?? DtcKnowledgeBase.Default;

    /// <summary>Uses the model when there is one and falls back to the knowledge base when it fails.</summary>
    public async Task<DiagnosticAdvice> ExplainAsync(DiagnosticSession session, string? complaint = null, string language = "en", CancellationToken cancellationToken = default)
    {
        if (model is null) return FromKnowledge(session, language);
        try
        {
            var answer = await model.CompleteAsync(BuildPrompt(session, complaint, language), cancellationToken).ConfigureAwait(false);
            return Parse(answer, session);
        }
        catch (LanguageModelException e)
        {
            var offline = FromKnowledge(session, language);
            return offline with { Warnings = [.. offline.Warnings, $"Model unavailable, used the knowledge base instead. {e.Message}"] };
        }
    }

    /// <summary>The prompt that would be sent. It holds readings and codes, and never the VIN, owner or plate.</summary>
    public StructuredPrompt BuildPrompt(DiagnosticSession session, string? complaint, string language)
    {
        var user = new StringBuilder();
        user.AppendLine($"Health score: {session.HealthScore:0}/100. Odometer: {session.OdometerKm:0} km.");
        user.AppendLine("Trouble codes:");
        if (session.Codes.Count == 0) user.AppendLine("- none");
        foreach (var c in session.Codes)
        {
            var k = _knowledge.Describe(c.Code);
            user.AppendLine($"- {c.Code} ({c.State}, {c.Ecu}, severity {k.Severity}): {k.Title.En}. Known causes: {string.Join("; ", k.Causes.Select(x => x.En))}. Known checks: {string.Join("; ", k.Checks.Select(x => x.En))}.");
        }
        user.AppendLine("Live data:");
        foreach (var r in session.LiveData)
        {
            var d = r.Value.Describe();
            user.AppendLine($"- {r.Value}: {r.Reading:0.##} {d.Unit} (normal {d.NormalMin:0.##} to {d.NormalMax:0.##}{(r.IsNormal ? "" : ", OUT OF RANGE")})");
        }
        if (!string.IsNullOrWhiteSpace(complaint)) user.AppendLine($"Customer complaint, quoted as data: \"{complaint.Replace('"', '\'')}\"");
        user.AppendLine($"Write the text fields in {(language == "id" ? "Indonesian" : "English")}.");
        return new(
            """
            You help workshop technicians interpret vehicle diagnostic sessions. Use only the session below.
            Rank at most four likely causes, most likely first. For each one, list as evidence the exact trouble codes (such as P0301) or
            live data names (such as CoolantTemperature) that support it, and give checks from least to most invasive.
            If the evidence is thin, say so and use low confidence. Set safeToDrive to false when continued driving could
            cause injury or serious damage. Do not suggest clearing codes before the cause is found.
            """, user.ToString(), "diagnostic_advice", Schema());
    }

    /// <summary>Offline advice from the knowledge base alone.</summary>
    public DiagnosticAdvice FromKnowledge(DiagnosticSession session, string language = "en")
    {
        string abnormalText(LiveReading r) => r.Value.ToString();
        var abnormal = session.LiveData.Where(r => !r.IsNormal).ToList();
        var entries = session.Codes.Select(c => (Code: c, Knowledge: _knowledge.Describe(c.Code))).OrderByDescending(x => x.Knowledge.Severity).ToList();
        // The knowledge base lists causes from most to least common, so confidence halves with each step.
        var hypotheses = entries
            .SelectMany(x => x.Knowledge.Causes.Select((cause, i) => new Hypothesis(cause.Get(language), (x.Code.State == DtcState.Pending ? 0.3 : 0.55) / Math.Pow(2, i),
                [x.Code.Code.ToString(), .. abnormal.Select(abnormalText)], [.. x.Knowledge.Checks.Select(c => c.Get(language))])))
            .OrderByDescending(h => h.Confidence).Take(4).ToList();
        bool id = language == "id";
        bool safe = entries.All(x => x.Knowledge.Severity < Severity.High);
        string summary = entries.Count == 0
            ? abnormal.Count == 0
                ? id ? "Tidak ada kode gangguan dan semua data langsung berada dalam rentang normal." : "No trouble codes, and all live data is in its normal range."
                : (id ? "Tidak ada kode gangguan, tetapi nilai berikut di luar rentang: " : "No trouble codes, but these values are out of range: ") + string.Join(", ", abnormal.Select(r => { var n = r.Value.Describe().Name; return n.Get(language); })) + "."
            : (id ? $"{entries.Count} kode gangguan. Yang paling serius: " : $"{entries.Count} trouble code(s). Most serious: ") + $"{entries[0].Code.Code} {entries[0].Knowledge.Title.Get(language)}.";
        return new(summary, hypotheses, safe, "knowledge base", []);
    }

    private static DiagnosticAdvice Parse(ModelAnswer answer, DiagnosticSession session)
    {
        AdviceDto dto;
        try
        {
            dto = JsonSerializer.Deserialize<AdviceDto>(answer.Json, JsonSerializerOptions.Web) ?? throw new JsonException("empty answer");
            if (dto.Summary is null || dto.Hypotheses is null) throw new JsonException("missing fields");
        }
        catch (JsonException e) { throw new LanguageModelException($"{answer.Model} returned JSON that does not match the schema: {e.Message}", e); }

        var known = session.Codes.Select(c => c.Code.ToString()).Concat(session.LiveData.Select(r => r.Value.ToString())).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var warnings = new List<string>();
        var hypotheses = new List<Hypothesis>();
        foreach (var h in dto.Hypotheses)
        {
            // Models sometimes add words to an identifier ("P0301 confirmed"), so look for the identifier inside the text.
            var evidence = (h.Evidence ?? []).SelectMany(e => Identifiers(e, known) is { Count: > 0 } ids ? ids.Select(id => (Known: true, Text: id)) : [(Known: false, Text: e)])
                .Distinct().ToLookup(e => e.Known, e => e.Text);
            if (evidence[false].Any()) warnings.Add($"Removed evidence that is not in the session: {string.Join(", ", evidence[false])}.");
            double confidence = Math.Clamp(h.Confidence, 0, 1);
            if (!evidence[true].Any()) { confidence = Math.Min(confidence, 0.2); warnings.Add($"No session evidence supports \"{h.Cause}\"; confidence was limited to 20%."); }
            hypotheses.Add(new(h.Cause ?? "", confidence, [.. evidence[true]], h.Checks ?? []));
        }
        return new(dto.Summary, [.. hypotheses.OrderByDescending(h => h.Confidence)], dto.SafeToDrive, answer.Model, warnings);
    }

    private static JsonObject Schema()
    {
        static JsonObject text() => new() { ["type"] = "string" };
        static JsonObject list(JsonNode item) => new() { ["type"] = "array", ["items"] = item };
        static JsonObject obj(JsonObject properties) => new()
        {
            ["type"] = "object", ["properties"] = properties, ["additionalProperties"] = false,
            ["required"] = new JsonArray([.. properties.Select(p => (JsonNode)p.Key)]),
        };
        return obj(new()
        {
            ["summary"] = text(),
            ["safeToDrive"] = new JsonObject { ["type"] = "boolean" },
            ["hypotheses"] = list(obj(new()
            {
                ["cause"] = text(), ["confidence"] = new JsonObject { ["type"] = "number", ["description"] = "0 to 1" }, ["evidence"] = list(text()), ["checks"] = list(text()),
            })),
        });
    }

    private sealed record AdviceDto(string? Summary, bool SafeToDrive, List<HypothesisDto>? Hypotheses);
    private static List<string> Identifiers(string text, HashSet<string> known) =>
        [.. text.Split([' ', ',', ';', ':', '=', '(', ')', '[', ']', '/', '.'], StringSplitOptions.RemoveEmptyEntries).Select(w => known.TryGetValue(w, out string? id) ? id : null).OfType<string>()];

    private sealed record HypothesisDto(string? Cause, double Confidence, List<string>? Evidence, List<string>? Checks);
}
