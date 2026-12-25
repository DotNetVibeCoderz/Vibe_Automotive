# Automotive.Net.AI

[All packages](README.md)

## Anomaly

`record` in `Automotive.Net.AI`

A stretch of a signal that does not fit its recent behaviour.

| Member | Description |
|---|---|
| `new Anomaly(double Start, double End, double PeakScore, double PeakValue)` | A stretch of a signal that does not fit its recent behaviour. |
| `double Start` |  |
| `double End` |  |
| `double PeakScore` |  |
| `double PeakValue` |  |

## AnomalyDetector

`static class` in `Automotive.Net.AI`

Finds outliers with a rolling median and median absolute deviation, which outliers themselves barely affect.

| Member | Description |
|---|---|
| `IReadOnlyList<Anomaly> Detect(TimeSeries series, int window = 60, double threshold = 6)` |  |

## CaseMatch

`record` in `Automotive.Net.AI`

| Member | Description |
|---|---|
| `new CaseMatch(RepairCase Case, double Similarity)` |  |
| `RepairCase Case` |  |
| `double Similarity` |  |

## CaseSearch

`class` in `Automotive.Net.AI`

Finds earlier repairs with a similar complaint.

| Member | Description |
|---|---|
| `new CaseSearch(ITextEmbedder embedder = default)` | Finds earlier repairs with a similar complaint. |
| `int Count` |  |
| `void Add(RepairCase repair)` |  |
| `IReadOnlyList<CaseMatch> Find(string complaint, int count = 3)` |  |

## DiagnosticAdvice

`record` in `Automotive.Net.AI`

Advice for a technician. It never triggers an action on a vehicle.

| Member | Description |
|---|---|
| `new DiagnosticAdvice(string Summary, IReadOnlyList<Hypothesis> Hypotheses, bool SafeToDrive, string Source, IReadOnlyList<string> Warnings)` | Advice for a technician. It never triggers an action on a vehicle. |
| `string Disclaimer` |  |
| `string Summary` |  |
| `IReadOnlyList<Hypothesis> Hypotheses` |  |
| `bool SafeToDrive` |  |
| `string Source` | Model name, or "knowledge base" for the offline path. |
| `IReadOnlyList<string> Warnings` | Problems found when the answer was checked against the session. |

## DiagnosticAssistant

`class` in `Automotive.Net.AI`

Explains a diagnostic session. Works offline from the knowledge base; with a language model it adds reasoning across symptoms, and every code and reading the model cites is checked against the session.

| Member | Description |
|---|---|
| `new DiagnosticAssistant(ILanguageModel model = default, DtcKnowledgeBase knowledge = default)` | Explains a diagnostic session. Works offline from the knowledge base; with a language model it adds reasoning across symptoms, and every code and reading the model cites is checked against the session. |
| `Task<DiagnosticAdvice> ExplainAsync(DiagnosticSession session, string complaint = default, string language = "en", CancellationToken cancellationToken = default)` | Uses the model when there is one and falls back to the knowledge base when it fails. |
| `StructuredPrompt BuildPrompt(DiagnosticSession session, string complaint, string language)` | The prompt that would be sent. It holds readings and codes, and never the VIN, owner or plate. |
| `DiagnosticAdvice FromKnowledge(DiagnosticSession session, string language = "en")` | Offline advice from the knowledge base alone. |

## FailureClassifier

`class` in `Automotive.Net.AI`

Logistic regression with standardised inputs: turns condition features into a failure risk.

| Member | Description |
|---|---|
| `IReadOnlyList<string> Features` |  |
| `IReadOnlyList<ValueTuple<string, double>> Influence` | Influence per standard deviation. The sign gives the direction. |
| `double Predict(ReadOnlySpan<double> x)` |  |
| `FailureClassifier Train(IReadOnlyList<string> features, IReadOnlyList<ValueTuple<double[], bool>> rows, double regularization = 0.01, int iterations = 600)` |  |

## Hypothesis

`record` in `Automotive.Net.AI`

A possible cause with the evidence behind it.

| Member | Description |
|---|---|
| `new Hypothesis(string Cause, double Confidence, IReadOnlyList<string> Evidence, IReadOnlyList<string> Checks)` | A possible cause with the evidence behind it. |
| `string Cause` |  |
| `double Confidence` | 0 to 1. An estimate for ordering the checks, not a measured probability. |
| `IReadOnlyList<string> Evidence` | Codes and readings from the session that support the cause. |
| `IReadOnlyList<string> Checks` |  |

## ILanguageModel

`interface` in `Automotive.Net.AI`

A language model that returns structured JSON. Claude is available through Automotive.Net.Adapters.Anthropic; `OpenAiCompatibleModel` covers Azure OpenAI, DeepSeek and local servers such as Ollama or vLLM.

| Member | Description |
|---|---|
| `string Name` |  |
| `bool SendsDataToService` | False when the model runs on this machine and no vehicle data leaves it. |
| `Task<ModelAnswer> CompleteAsync(StructuredPrompt prompt, CancellationToken cancellationToken = default)` |  |

## ITextEmbedder

`interface` in `Automotive.Net.AI`

Turns text into a vector; similar texts get similar vectors.

| Member | Description |
|---|---|
| `string Name` |  |
| `float[] Embed(string text)` |  |

## JsonContract

`enum` in `Automotive.Net.AI`

How the service receives the JSON contract.

Values: `Schema`, `JsonObject`

## LanguageModelException

`class` in `Automotive.Net.AI`

The model gave no usable answer: a refusal, a cut-off reply or a service error.

| Member | Description |
|---|---|
| `new LanguageModelException(string message, Exception inner = default)` | The model gave no usable answer: a refusal, a cut-off reply or a service error. |

## LifeObservation

`struct` in `Automotive.Net.AI`

Observed life of one component.

| Member | Description |
|---|---|
| `new LifeObservation(double Usage, bool Failed)` | Observed life of one component. |
| `double Usage` |  |
| `bool Failed` | False when the component was still working at the last observation (censored). |

## ModelAnswer

`record` in `Automotive.Net.AI`

Answer text plus what it cost.

| Member | Description |
|---|---|
| `new ModelAnswer(string Json, string Model, long InputTokens = 0, long OutputTokens = 0)` | Answer text plus what it cost. |
| `string Json` |  |
| `string Model` |  |
| `long InputTokens` |  |
| `long OutputTokens` |  |

## OpenAiCompatibleModel

`class` in `Automotive.Net.AI`

Client for services with an OpenAI-style `/chat/completions` endpoint.

| Member | Description |
|---|---|
| `new OpenAiCompatibleModel(HttpClient http, Uri endpoint, string model, Action<HttpRequestMessage> authorize, JsonContract contract = Schema)` |  |
| `string Name` |  |
| `bool SendsDataToService` |  |
| `OpenAiCompatibleModel Azure(HttpClient http, Uri resource, string deployment, string apiKey)` | Azure OpenAI resource, for example `https://name.openai.azure.com/`. |
| `OpenAiCompatibleModel DeepSeek(HttpClient http, string model, string apiKey)` |  |
| `OpenAiCompatibleModel Local(HttpClient http, Uri baseAddress, string model)` | A server on this machine, for example Ollama at `http://localhost:11434/v1/`. |
| `Task<ModelAnswer> CompleteAsync(StructuredPrompt prompt, CancellationToken cancellationToken = default)` |  |

## RepairCase

`record` in `Automotive.Net.AI`

A solved repair that can help with a new complaint.

| Member | Description |
|---|---|
| `new RepairCase(string Id, string Complaint, string Resolution)` | A solved repair that can help with a new complaint. |
| `string Id` |  |
| `string Complaint` |  |
| `string Resolution` |  |

## SpellingEmbedder

`class` in `Automotive.Net.AI`

Offline embedder that compares spelling: words and three-letter groups. It does not understand synonyms.

| Member | Description |
|---|---|
| `new SpellingEmbedder(int size = 512)` | Offline embedder that compares spelling: words and three-letter groups. It does not understand synonyms. |
| `string Name` |  |
| `float[] Embed(string text)` |  |

## StructuredPrompt

`record` in `Automotive.Net.AI`

One request for a JSON answer that follows a schema.

| Member | Description |
|---|---|
| `new StructuredPrompt(string System, string User, string SchemaName, JsonObject Schema)` | One request for a JSON answer that follows a schema. |
| `string System` |  |
| `string User` |  |
| `string SchemaName` |  |
| `JsonObject Schema` | JSON Schema of the answer. Objects need `required` and `additionalProperties: false`. |

## WeibullModel

`record` in `Automotive.Net.AI`

Weibull life model fitted by maximum likelihood, including components that have not failed yet.

| Member | Description |
|---|---|
| `new WeibullModel(double Shape, double Scale)` | Weibull life model fitted by maximum likelihood, including components that have not failed yet. |
| `double Shape` | Below 1: early failures. About 1: random. Above 1: wear-out. |
| `double Scale` | Usage at which 63.2% have failed. |
| `double Reliability(double usage)` |  |
| `double LifeAt(double failedShare)` | Usage by which the given share has failed. `LifeAt(0.1)` is the B10 life. |
| `double FailureProbability(double usage, double horizon)` | Probability of failing within the next `horizon`, given survival up to now. |
| `double RemainingLife(double usage)` | Median remaining usage, given survival up to now. |
| `double OptimalReplacement(double plannedCost, double failureCost)` | Replacement interval with the lowest cost per unit of usage. Infinite when wear-out is too weak to plan for. |
| `WeibullModel Fit(IReadOnlyCollection<LifeObservation> data)` |  |
