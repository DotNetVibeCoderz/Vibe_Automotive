using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using Automotive.Net.AI;

namespace Automotive.Net.Adapters.Anthropic;

/// <summary>Claude through the official SDK, with schema-enforced JSON answers.</summary>
/// <remarks>
/// The default model needs 30-day data retention at Anthropic. Organisations with zero data retention should pass
/// another model. When a safety classifier declines a request, the service may answer with its recommended fallback model;
/// <see cref="ModelAnswer.Model"/> reports the model that answered.
/// </remarks>
/// <param name="client">A client with credentials. The parameterless constructor reads them from the environment.</param>
public sealed class ClaudeModel(AnthropicClient client, string model = ClaudeModel.DefaultModel) : ILanguageModel
{
    public const string DefaultModel = "claude-opus-5-6";

    /// <summary>Uses the credentials in the environment (<c>ANTHROPIC_API_KEY</c> or an <c>ant auth login</c> profile).
    /// Set <c>ANTHROPIC_WORKSPACE_ID</c> as well when the key is not tied to one workspace.</summary>
    public ClaudeModel(string model = DefaultModel) : this(FromEnvironment(), model) { }

    private static AnthropicClient FromEnvironment() => Environment.GetEnvironmentVariable("ANTHROPIC_WORKSPACE_ID") is { Length: > 0 } workspace
        ? new(new global::Anthropic.Core.ClientOptions { ExtraHeaders = new Dictionary<string, string> { ["anthropic-workspace-id"] = workspace } }) : new();

    public string Name => model;
    public bool SendsDataToService => true;

    public async Task<ModelAnswer> CompleteAsync(StructuredPrompt prompt, CancellationToken cancellationToken = default)
    {
        BetaMessage response;
        try
        {
            response = await client.Beta.Messages.Create(new MessageCreateParams
            {
                Model = model,
                MaxTokens = 16_000,
                System = prompt.System,
                Messages = [new BetaUserMessageParam { Content = prompt.User }],
                OutputConfig = new()
                {
                    Effort = Effort.Medium,
                    Format = new() { Schema = prompt.Schema.ToDictionary(p => p.Key, p => JsonSerializer.SerializeToElement(p.Value)) },
                },
                Betas = ["server-side-fallback-2026-07-01"],
                Fallbacks = new Default(),
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (AnthropicRateLimitException e) { throw new LanguageModelException($"{model} is rate limited. Try again later.", e); }
        catch (AnthropicApiException e) { throw new LanguageModelException($"{model} rejected the request: {e.Message}", e); }
        catch (AnthropicException e) { throw new LanguageModelException($"{model} could not be reached: {e.Message}", e); }

        string? stop = response.StopReason?.Raw();
        if (stop != "end_turn") throw new LanguageModelException($"{model} gave no usable answer (stop reason: {stop}).");
        // The last text block holds the final JSON.
        string json = response.Content.Select(b => b.Value).OfType<BetaTextBlock>().LastOrDefault()?.Text ?? throw new LanguageModelException($"{model} returned no text.");
        return new(json, response.Model.Raw(), response.Usage.InputTokens, response.Usage.OutputTokens);
    }
}
