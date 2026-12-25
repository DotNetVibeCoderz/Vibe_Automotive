using Automotive.Net.AI;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Telematics;

namespace Automotive.Net.Tests;

public class ElectronicsTests
{
    private static readonly Vin TestVin = Vin.Create("MHK", "GR15S", 2026, "J000123");

    [Fact]
    public void Dbc_messages_encode_and_decode()
    {
        foreach (var m in GraviCan.Database.Messages)
        {
            var values = m.Signals.ToDictionary(s => s.Name, s => Math.Round((Math.Max(s.Min, -20) + Math.Min(s.Max, 80)) / 2 / s.Factor) * s.Factor);
            var decoded = m.Decode(m.Encode(values));
            foreach (var (name, v) in values) Assert.Equal(v, decoded[name], m.Signal(name).Factor * 0.51);
        }
        var rpm = GraviCan.Database.Message("EngineStatus").Decode([0x0B, 0xB8, 0, 0, 0, 0, 0, 0])["EngineSpeed"]; // Motorola order: 0x0BB8 * 0.25
        Assert.Equal(750, rpm);
    }

    [Theory]
    [InlineData("P0301", 0x0301)]
    [InlineData("C0035", 0x4035)]
    [InlineData("B1000", 0x9000)]
    [InlineData("U0100", 0xC100)]
    public void Dtc_text_matches_the_two_byte_form(string text, int raw)
    {
        Assert.Equal((ushort)raw, DtcCode.Parse(text).Raw);
        Assert.Equal(text, DtcCode.FromRaw((ushort)raw).Code);
    }

    [Fact]
    public async Task Scan_finds_the_fault_and_clearing_needs_authorization()
    {
        var vehicle = new VirtualVehicle(TestVin).Inject(VirtualFault.Overheating);
        await using var link = new SimulatedDiagnosticLink(vehicle);
        var service = new DiagnosticService();
        var healthy = await service.ScanAsync(new SimulatedDiagnosticLink(new(TestVin)), OperationContext.Simulated(), "v0");
        var session = await service.ScanAsync(link, OperationContext.Simulated(), "v1", 45_000);
        Assert.Equal(100, healthy.HealthScore);
        Assert.True(session.HealthScore < 60);
        Assert.Contains(session.Codes, c => c.Code.Code == "P0217");
        Assert.Contains(session.LiveData, r => r.Value == LiveValue.CoolantTemperature && !r.IsNormal);
        Assert.Contains(session.Recommendations, r => r.ComponentId == "cooling");
        await Assert.ThrowsAsync<OperationNotPermittedException>(() => service.ClearCodesAsync(link, new(OperationMode.ReadOnlyDiagnostics, "tech"), "v1"));
        Assert.NotEmpty(vehicle.Codes);
        await service.ClearCodesAsync(link, OperationContext.Simulated(), "v1");
        Assert.Empty(vehicle.Codes);
        Assert.Contains("P0217", DiagnosticReport.ToMarkdown(session, language: "id"));
        Assert.DoesNotContain("<script", DiagnosticReport.ToHtml(session with { VehicleId = "<script>" }));
    }

    private sealed class FakeModel(string json) : ILanguageModel
    {
        public StructuredPrompt? Seen;
        public string Name => "fake";
        public bool SendsDataToService => false;
        public Task<ModelAnswer> CompleteAsync(StructuredPrompt prompt, CancellationToken cancellationToken = default) { Seen = prompt; return Task.FromResult(new ModelAnswer(json, Name)); }
    }

    [Fact]
    public async Task Assistant_checks_the_model_against_the_session_and_falls_back()
    {
        var session = await new DiagnosticService().ScanAsync(new SimulatedDiagnosticLink(new VirtualVehicle(TestVin).Inject(VirtualFault.CylinderOneMisfire)), OperationContext.Simulated(), "v1");
        var model = new FakeModel("""{"summary":"s","safeToDrive":true,"hypotheses":[{"cause":"coil","confidence":0.8,"evidence":["P0301 (Confirmed): Cylinder 1 misfire"],"checks":["swap"]},{"cause":"turbo","confidence":0.9,"evidence":["P9999"],"checks":[]}]}""");
        var advice = await new DiagnosticAssistant(model).ExplainAsync(session, "shakes at idle");
        Assert.Equal("coil", advice.Hypotheses[0].Cause);
        Assert.Equal(["P0301"], advice.Hypotheses[0].Evidence);
        Assert.Equal(0.2, advice.Hypotheses[1].Confidence);
        Assert.NotEmpty(advice.Warnings);
        Assert.DoesNotContain(TestVin.Value, model.Seen!.User);

        var offline = await new DiagnosticAssistant(new FakeModel("not json")).ExplainAsync(session);
        Assert.Equal("knowledge base", offline.Source);
        Assert.NotEmpty(offline.Hypotheses);
        Assert.Contains("Model unavailable", Assert.Single(offline.Warnings));
    }

    [Fact]
    public void Trips_split_on_ignition_and_harsh_braking_lowers_the_score()
    {
        var t0 = new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero);
        TelemetryPacket[] drive(int start, double braking) => [.. Enumerable.Range(0, 120).Select(i =>
            new TelemetryPacket("v1", t0.AddSeconds(start + i), new(-6.2 + (start + i) * 0.0001, 106.8), i == 119 ? 0 : 40, i < 119, AccelerationMs2: i % 20 == 10 ? braking : 0))];
        var trips = TripAnalyzer.Detect([.. drive(0, -1), .. drive(3600, -5)]);
        Assert.Equal(2, trips.Count);
        Assert.InRange(trips[0].DistanceKm, 1.2, 1.4);
        Assert.True(TripAnalyzer.Score(trips[1]).Score < TripAnalyzer.Score(trips[0]).Score);
    }

    [Fact]
    public async Task Telemetry_buffer_keeps_packets_when_offline()
    {
        var buffer = new TelemetryBuffer();
        for (int i = 0; i < 5; i++) buffer.Add(new("v", DateTimeOffset.UnixEpoch.AddSeconds(i), new(0, 0), 0, true));
        Assert.Equal(0, await buffer.FlushAsync((_, _) => ValueTask.FromResult(false)));
        Assert.Equal(5, buffer.Count);
        Assert.Equal(5, await buffer.FlushAsync((_, _) => ValueTask.FromResult(true)));
        Assert.Equal(0, buffer.Count);
    }

    [Fact]
    public void Attention_monitor_separates_blinks_tiredness_and_microsleep()
    {
        var t0 = new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero);
        // Closed for the given milliseconds at the start of every period, ten frames a second.
        AttentionState Drive(int closedMs, int periodMs, int seconds, bool face = true)
        {
            var monitor = new AttentionMonitor(); AttentionState state = null!;
            for (int ms = 0; ms <= seconds * 1000; ms += 100) state = monitor.Add(new(t0.AddMilliseconds(ms), ms % periodMs < closedMs ? 1 : 0.1, face));
            return state;
        }
        Assert.Equal(DriverAttention.Alert, Drive(200, 4000, 59).Attention);
        var tired = Drive(1000, 4000, 119);
        Assert.Equal(DriverAttention.Tired, tired.Attention); Assert.Equal(0.25, tired.ClosedShare, 0.03);
        Assert.Equal(DriverAttention.Unknown, Drive(0, 4000, 30, face: false).Attention);
        Assert.Equal(DriverAttention.Unknown, Drive(0, 4000, 5).Attention);

        var asleep = new AttentionMonitor(); AttentionState last = null!;
        for (int ms = 0; ms <= 2000; ms += 100) last = asleep.Add(new(t0.AddMilliseconds(ms), 1));
        Assert.Equal(DriverAttention.Microsleep, last.Attention);
        // A pause in the video is not closed-eye time.
        Assert.NotEqual(DriverAttention.Microsleep, asleep.Add(new(t0.AddSeconds(30), 1)).Attention);
        Assert.Throws<ArgumentException>(() => asleep.Add(new(t0, 0)));
    }

    [Fact]
    public void Case_search_finds_similar_wording_offline()
    {
        var search = new CaseSearch();
        search.Add(new("coil", "Engine shakes at idle", "Replaced coil")); search.Add(new("pads", "Brakes squeal", "Replaced pads"));
        Assert.Equal("coil", search.Find("the engine is shaking at idle")[0].Case.Id);
        Assert.Equal("pads", search.Find("squealing brake", 1).Single().Case.Id);
        Assert.Empty(search.Find("..."));
    }
}
