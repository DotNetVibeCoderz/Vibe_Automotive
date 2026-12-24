# Automotive.Net.Adapters.Anthropic

[All packages](README.md)

## ClaudeModel

`class` in `Automotive.Net.Adapters.Anthropic`

Claude through the official SDK, with schema-enforced JSON answers.

| Member | Description |
|---|---|
| `new ClaudeModel(AnthropicClient client, string model = "claude-opus-5-6")` | Claude through the official SDK, with schema-enforced JSON answers. |
| `new ClaudeModel(string model = "claude-opus-5-6")` | Uses the credentials in the environment (`ANTHROPIC_API_KEY` or an `ant auth login` profile). Set `ANTHROPIC_WORKSPACE_ID` as well when the key is not tied to one workspace. |
| `string DefaultModel` |  |
| `string Name` |  |
| `bool SendsDataToService` |  |
| `Task<ModelAnswer> CompleteAsync(StructuredPrompt prompt, CancellationToken cancellationToken = default)` |  |
