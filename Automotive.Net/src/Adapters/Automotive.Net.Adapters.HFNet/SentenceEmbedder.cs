using Automotive.Net.AI;
using Gravicode.HFNet.GraviTransformers;

namespace Automotive.Net.Adapters.HFNet;

/// <summary>Sentence vectors from a Hugging Face encoder, for <see cref="CaseSearch"/>. The model runs locally.</summary>
public sealed class SentenceEmbedder(TransformerModel model, string name) : ITextEmbedder, IDisposable
{
    /// <summary>Understands about 50 languages, including English and Indonesian.</summary>
    public const string DefaultModel = "sentence-transformers/paraphrase-multilingual-MiniLM-L12-v2";

    public string Name => name;

    /// <summary>Loads a model from the local cache, or downloads it from Hugging Face the first time.</summary>
    public static SentenceEmbedder Load(string repository = DefaultModel) => new(TransformerModel.Load(repository), repository);

    public float[] Embed(string text) => string.IsNullOrWhiteSpace(text) ? new float[model.Config.HiddenSize] : [.. model.Embed(text, 128).ToArray().Select(v => (float)v)];

    public void Dispose() => model.Dispose();
}
