using System.Numerics.Tensors;

namespace Automotive.Net.AI;

/// <summary>Turns text into a vector; similar texts get similar vectors.</summary>
public interface ITextEmbedder
{
    string Name { get; }
    float[] Embed(string text);
}

/// <summary>Offline embedder that compares spelling: words and three-letter groups. It does not understand synonyms.</summary>
public sealed class SpellingEmbedder(int size = 512) : ITextEmbedder
{
    public string Name => "spelling";

    public float[] Embed(string text)
    {
        var v = new float[size];
        foreach (string word in text.ToLowerInvariant().Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            v[Hash(word) % (uint)size] += 1;
            string padded = $" {word} ";
            for (int i = 0; i + 3 <= padded.Length; i++) v[Hash(padded.AsSpan(i, 3)) % (uint)size] += 0.5f;
        }
        return v;
    }

    private static readonly char[] Separators = [.. " \t\r\n.,;:!?()[]{}\"'/\\-+*="];

    // string.GetHashCode differs between runs, so vectors could not be stored.
    private static uint Hash(ReadOnlySpan<char> s)
    {
        uint h = 2166136261;
        foreach (char c in s) h = (h ^ c) * 16777619;
        return h;
    }
}

/// <summary>A solved repair that can help with a new complaint.</summary>
public sealed record RepairCase(string Id, string Complaint, string Resolution);

public sealed record CaseMatch(RepairCase Case, double Similarity);

/// <summary>Finds earlier repairs with a similar complaint.</summary>
public sealed class CaseSearch(ITextEmbedder? embedder = null)
{
    private readonly ITextEmbedder _embedder = embedder ?? new SpellingEmbedder();
    private readonly List<(RepairCase Case, float[] Vector)> _cases = [];

    public int Count => _cases.Count;
    public void Add(RepairCase repair) => _cases.Add((repair, _embedder.Embed(repair.Complaint)));

    public IReadOnlyList<CaseMatch> Find(string complaint, int count = 3)
    {
        var query = _embedder.Embed(complaint);
        // A text without words has no direction and matches nothing.
        if (TensorPrimitives.Norm(query) == 0) return [];
        return [.. _cases.Where(c => TensorPrimitives.Norm(c.Vector) > 0).Select(c => new CaseMatch(c.Case, TensorPrimitives.CosineSimilarity(query, c.Vector))).OrderByDescending(m => m.Similarity).Take(count)];
    }
}
