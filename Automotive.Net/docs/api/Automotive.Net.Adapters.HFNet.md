# Automotive.Net.Adapters.HFNet

[All packages](README.md)

## SentenceEmbedder

`class` in `Automotive.Net.Adapters.HFNet`

Sentence vectors from a Hugging Face encoder, for `CaseSearch`. The model runs locally.

| Member | Description |
|---|---|
| `new SentenceEmbedder(TransformerModel model, string name)` | Sentence vectors from a Hugging Face encoder, for `CaseSearch`. The model runs locally. |
| `string DefaultModel` | Understands about 50 languages, including English and Indonesian. |
| `string Name` |  |
| `SentenceEmbedder Load(string repository = "sentence-transformers/paraphrase-multilingual-MiniLM-L12-v2")` | Loads a model from the local cache, or downloads it from Hugging Face the first time. |
| `float[] Embed(string text)` |  |
| `void Dispose()` |  |
