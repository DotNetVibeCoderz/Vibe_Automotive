using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Automotive.Net.AI;

/// <summary>One request for a JSON answer that follows a schema.</summary>
/// <param name="Schema">JSON Schema of the answer. Objects need <c>required</c> and <c>additionalProperties: false</c>.</param>
public sealed record StructuredPrompt(string System, string User, string SchemaName, JsonObject Schema);

/// <summary>Answer text plus what it cost.</summary>
public sealed record ModelAnswer(string Json, string Model, long InputTokens = 0, long OutputTokens = 0);

/// <summary>The model gave no usable answer: a refusal, a cut-off reply or a service error.</summary>
public sealed class LanguageModelException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// A language model that returns structured JSON. Claude is available through Automotive.Net.Adapters.Anthropic;
/// <see cref="OpenAiCompatibleModel"/> covers Azure OpenAI, DeepSeek and local servers such as Ollama or vLLM.
/// </summary>
public interface ILanguageModel
{
    string Name { get; }

    /// <summary>False when the model runs on this machine and no vehicle data leaves it.</summary>
    bool SendsDataToService { get; }

    /// <exception cref="LanguageModelException">No usable answer.</exception>
    Task<ModelAnswer> CompleteAsync(StructuredPrompt prompt, CancellationToken cancellationToken = default);
}

/// <summary>How the service receives the JSON contract.</summary>
public enum JsonContract
{
    /// <summary>The service enforces the schema (<c>response_format: json_schema</c>).</summary>
    Schema,
    /// <summary>The service only promises valid JSON; the schema goes into the prompt.</summary>
    JsonObject,
}

/// <summary>Client for services with an OpenAI-style <c>/chat/completions</c> endpoint.</summary>
public sealed class OpenAiCompatibleModel : ILanguageModel
{
    private readonly HttpClient _http;
    private readonly Uri _endpoint;
    private readonly string _model;
    private readonly JsonContract _contract;
    private readonly Action<HttpRequestMessage> _authorize;

    /// <param name="endpoint">Full URL of the chat completions endpoint.</param>
    /// <param name="authorize">Adds the credentials to each request.</param>
    public OpenAiCompatibleModel(HttpClient http, Uri endpoint, string model, Action<HttpRequestMessage> authorize, JsonContract contract = JsonContract.Schema) =>
        (_http, _endpoint, _model, _authorize, _contract) = (http, endpoint, model, authorize, contract);

    public string Name => _model;
    public bool SendsDataToService => !_endpoint.IsLoopback;

    /// <summary>Azure OpenAI resource, for example <c>https://name.openai.azure.com/</c>.</summary>
    public static OpenAiCompatibleModel Azure(HttpClient http, Uri resource, string deployment, string apiKey) =>
        new(http, new Uri(resource, "openai/v1/chat/completions"), deployment, r => r.Headers.Add("api-key", apiKey));

    public static OpenAiCompatibleModel DeepSeek(HttpClient http, string model, string apiKey) =>
        new(http, new Uri("https://api.deepseek.com/chat/completions"), model, r => r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey), JsonContract.JsonObject);

    /// <summary>A server on this machine, for example Ollama at <c>http://localhost:11434/v1/</c>.</summary>
    public static OpenAiCompatibleModel Local(HttpClient http, Uri baseAddress, string model) =>
        new(http, new Uri(baseAddress, "chat/completions"), model, _ => { });

    public async Task<ModelAnswer> CompleteAsync(StructuredPrompt prompt, CancellationToken cancellationToken = default)
    {
        string system = _contract == JsonContract.Schema ? prompt.System
            : $"{prompt.System}\n\nAnswer with one JSON object that follows this JSON Schema:\n{prompt.Schema.ToJsonString()}";
        var body = new JsonObject
        {
            ["model"] = _model,
            ["messages"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = system },
                new JsonObject { ["role"] = "user", ["content"] = prompt.User }),
            ["response_format"] = _contract == JsonContract.Schema
                ? new JsonObject
                {
                    ["type"] = "json_schema",
                    ["json_schema"] = new JsonObject { ["name"] = prompt.SchemaName, ["strict"] = true, ["schema"] = prompt.Schema.DeepClone() },
                }
                : new JsonObject { ["type"] = "json_object" },
        };
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint) { Content = JsonContent.Create(body) };
            _authorize(request);
            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            string text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw new LanguageModelException($"{_model} returned HTTP {(int)response.StatusCode}: {text[..Math.Min(text.Length, 400)]}");
            var root = JsonNode.Parse(text);
            var choice = root?["choices"]?[0];
            if (choice?["message"]?["refusal"]?.GetValue<string>() is { Length: > 0 } refusal) throw new LanguageModelException($"{_model} declined: {refusal}");
            if (choice?["finish_reason"]?.GetValue<string>() is string reason and not "stop") throw new LanguageModelException($"{_model} stopped early: {reason}.");
            string content = choice?["message"]?["content"]?.GetValue<string>() ?? throw new LanguageModelException($"{_model} returned no content.");
            return new(content, _model, root?["usage"]?["prompt_tokens"]?.GetValue<long>() ?? 0, root?["usage"]?["completion_tokens"]?.GetValue<long>() ?? 0);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || e is TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new LanguageModelException($"{_model} could not be reached: {e.Message}", e);
        }
    }
}
