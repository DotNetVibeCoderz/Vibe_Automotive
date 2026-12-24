using System.Collections.Concurrent;
using Automotive.Net;
using Automotive.Net.AI;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Vehicles;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddSingleton<DiagnosticService>();
// Pass an ILanguageModel to use a language model. Without one the assistant uses the built-in knowledge base.
builder.Services.AddSingleton(new DiagnosticAssistant());
// Replace this registration to reach real vehicles, for example with IoTComDiagnosticLink from Automotive.Net.Adapters.IoTCom.
builder.Services.AddSingleton<Func<string, IDiagnosticLink>>(_ => _ => new SimulatedDiagnosticLink(
    new VirtualVehicle(Vin.Create("MHK", "GR15S", 2026, "J000123")).Inject(VirtualFault.CylinderOneMisfire)));
var app = builder.Build();

// Sessions stay in memory. Use Automotive.Net.Adapters.Sqlite to keep them.
var sessions = new ConcurrentDictionary<string, DiagnosticSession>();

app.MapGet("/", () => new[] { "GET /codes/{code}", "POST /vehicles/{id}/scan", "GET /vehicles/{id}/report", "GET /vehicles/{id}/advice" });

app.MapGet("/codes/{code}", (string code) => DtcCode.TryParse(code, out var dtc)
    ? Results.Ok(new { dtc.Code, Knowledge = DtcKnowledgeBase.Default.Describe(dtc) })
    : Results.BadRequest(new { error = "Give a trouble code such as P0301." }));

app.MapPost("/vehicles/{id}/scan", async (string id, DiagnosticService service, Func<string, IDiagnosticLink> connect, CancellationToken token) =>
{
    await using var link = connect(id);
    var session = sessions[id] = await service.ScanAsync(link, OperationContext.Simulated("api"), id, cancellationToken: token);
    return new { session.Vin, session.HealthScore, Codes = session.Codes.Select(c => new { c.Code.Code, c.State, c.Ecu, DtcKnowledgeBase.Default.Describe(c.Code).Severity }) };
});

app.MapGet("/vehicles/{id}/report", (string id) => sessions.TryGetValue(id, out var session)
    ? Results.Content(DiagnosticReport.ToHtml(session), "text/html; charset=utf-8")
    : Results.NotFound(new { error = "Scan this vehicle first." }));

app.MapGet("/vehicles/{id}/advice", async (string id, DiagnosticAssistant assistant, CancellationToken token) => sessions.TryGetValue(id, out var session)
    ? Results.Ok(await assistant.ExplainAsync(session, cancellationToken: token))
    : Results.NotFound(new { error = "Scan this vehicle first." }));

app.Run();
