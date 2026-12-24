# Automotive.Net.Diagnostics

[All packages](README.md)

## DiagnosticReport

`static class` in `Automotive.Net.Diagnostics`

Bilingual session reports.

| Member | Description |
|---|---|
| `string ToMarkdown(DiagnosticSession s, DtcKnowledgeBase knowledge = default, string language = "en")` |  |
| `string ToHtml(DiagnosticSession s, DtcKnowledgeBase knowledge = default, string language = "en")` | A self-contained printable HTML page. |

## DiagnosticService

`class` in `Automotive.Net.Diagnostics`

Runs diagnostic workflows over any `IDiagnosticLink`, with permission checks and an audit trail.

| Member | Description |
|---|---|
| `new DiagnosticService(DtcKnowledgeBase knowledge = default, IEventBus events = default, ISafetyPolicy policy = default, IAuditTrail audit = default)` | Runs diagnostic workflows over any `IDiagnosticLink`, with permission checks and an audit trail. |
| `DtcKnowledgeBase Knowledge` |  |
| `Task<DiagnosticSession> ScanAsync(IDiagnosticLink link, OperationContext context, string vehicleId, double odometerKm = 0, CancellationToken cancellationToken = default)` | Scans the vehicle: identification, ECUs, trouble codes and live data. Never writes to the vehicle. |
| `Task ClearCodesAsync(IDiagnosticLink link, OperationContext context, string vehicleId, CancellationToken cancellationToken = default)` | Clears trouble codes when the operation mode and authorization allow it. |

## DiagnosticSession

`record` in `Automotive.Net.Diagnostics`

Complete result of one diagnostic session.

| Member | Description |
|---|---|
| `string Id` |  |
| `string VehicleId` |  |
| `string Vin` |  |
| `OperationContext Context` |  |
| `DateTimeOffset StartedAt` |  |
| `string Link` |  |
| `double OdometerKm` |  |
| `IReadOnlyList<EcuInfo> Ecus` |  |
| `IReadOnlyList<TroubleCode> Codes` |  |
| `IReadOnlyList<LiveReading> LiveData` |  |
| `double HealthScore` |  |
| `IReadOnlyList<ServiceRecommendation> Recommendations` |  |

## DtcKnowledge

`record` in `Automotive.Net.Diagnostics`

What the knowledge base knows about a trouble code. The first cause is the most common.

| Member | Description |
|---|---|
| `new DtcKnowledge(string Code, LocalizedText Title, Severity Severity, string ComponentId, IReadOnlyList<LocalizedText> Causes, IReadOnlyList<LocalizedText> Checks)` | What the knowledge base knows about a trouble code. The first cause is the most common. |
| `string Code` |  |
| `LocalizedText Title` |  |
| `Severity Severity` |  |
| `string ComponentId` | Component the code points at; workshops use it to look up parts and labour. |
| `IReadOnlyList<LocalizedText> Causes` |  |
| `IReadOnlyList<LocalizedText> Checks` |  |

## DtcKnowledgeBase

`class` in `Automotive.Net.Diagnostics`

Trouble code knowledge base. Unknown codes still get a description from the SAE J2012 structure.

| Member | Description |
|---|---|
| `new DtcKnowledgeBase(IEnumerable<DtcKnowledge> entries)` |  |
| `DtcKnowledgeBase Default` | The built-in generic codes. |
| `IReadOnlyCollection<DtcKnowledge> Entries` |  |
| `DtcKnowledge Find(DtcCode code)` |  |
| `DtcKnowledgeBase With(IEnumerable<DtcKnowledge> entries)` | Returns a copy with extra or replaced entries, for example manufacturer codes. |
| `DtcKnowledge Describe(DtcCode code)` |  |

## HealthScorer

`static class` in `Automotive.Net.Diagnostics`

Vehicle health from 0 (do not drive) to 100 (no findings).

| Member | Description |
|---|---|
| `double Score(IReadOnlyList<TroubleCode> codes, IReadOnlyList<LiveReading> live, DtcKnowledgeBase knowledge)` |  |

## LiveReading

`record` in `Automotive.Net.Diagnostics`

A live value read during a session.

| Member | Description |
|---|---|
| `new LiveReading(LiveValue Value, double Reading)` | A live value read during a session. |
| `LiveValue Value` |  |
| `double Reading` |  |
| `bool IsNormal` |  |

## RecommendationEngine

`static class` in `Automotive.Net.Diagnostics`

Turns codes and abnormal values into prioritised work.

| Member | Description |
|---|---|
| `IReadOnlyList<ServiceRecommendation> Recommend(IReadOnlyList<TroubleCode> codes, IReadOnlyList<LiveReading> live, DtcKnowledgeBase knowledge)` |  |

## ServiceRecommendation

`record` in `Automotive.Net.Diagnostics`

What to do about a finding.

| Member | Description |
|---|---|
| `new ServiceRecommendation(string ComponentId, LocalizedText Action, Severity Priority, IReadOnlyList<string> Codes)` | What to do about a finding. |
| `string ComponentId` |  |
| `LocalizedText Action` |  |
| `Severity Priority` |  |
| `IReadOnlyList<string> Codes` |  |

## SessionComparison

`record` in `Automotive.Net.Diagnostics`

Change between two sessions of the same vehicle.

| Member | Description |
|---|---|
| `new SessionComparison(IReadOnlyList<DtcCode> Resolved, IReadOnlyList<DtcCode> New, IReadOnlyList<DtcCode> Persistent, double HealthChange)` | Change between two sessions of the same vehicle. |
| `IReadOnlyList<DtcCode> Resolved` |  |
| `IReadOnlyList<DtcCode> New` |  |
| `IReadOnlyList<DtcCode> Persistent` |  |
| `double HealthChange` |  |
| `SessionComparison Compare(DiagnosticSession before, DiagnosticSession after)` |  |

## Severity

`enum` in `Automotive.Net.Diagnostics`

Values: `Info`, `Low`, `Medium`, `High`, `Critical`
