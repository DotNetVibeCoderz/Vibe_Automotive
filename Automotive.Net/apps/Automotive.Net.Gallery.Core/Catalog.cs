using System.Reflection;
using System.Runtime.Loader;
using System.Text.RegularExpressions;

namespace Automotive.Net.Gallery;

/// <summary>All samples: the built-in ones and those of plugins.</summary>
public sealed class GalleryCatalog
{
    private readonly Dictionary<string, GallerySample> _byId;

    public GalleryCatalog(IEnumerable<GallerySample>? extra = null)
    {
        GallerySample[] all = [.. Samples.VehicleSamples.All, .. Samples.EngineeringSamples.All, .. Samples.SimulationSamples.All, .. Samples.OperationsSamples.All, .. Samples.IntelligenceSamples.All, .. Samples.BusinessSamples.All, .. extra ?? []];
        _byId = all.ToDictionary(s => s.Id);
        All = [.. Workspace.All.Concat(all.Select(s => s.Workspace)).Distinct().SelectMany(w => all.Where(s => s.Workspace == w))];
    }

    public IReadOnlyList<GallerySample> All { get; }
    public IEnumerable<Workspace> Workspaces => All.Select(s => s.Workspace).Distinct();
    public GallerySample? Find(string id) => _byId.GetValueOrDefault(id);

    /// <summary>Loads plugins from a folder. Plugins run with full trust, so install only those you trust.</summary>
    /// <param name="problem">Receives the file name and reason for a plugin that could not be loaded.</param>
    public static IReadOnlyList<GallerySample> LoadPlugins(string folder, Action<string, string>? problem = null)
    {
        var samples = new List<GallerySample>();
        if (!Directory.Exists(folder)) return samples;
        foreach (string file in Directory.EnumerateFiles(folder, "*.dll").Order())
        {
            try
            {
                var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(file));
                foreach (var type in assembly.GetExportedTypes().Where(t => !t.IsAbstract && t.IsAssignableTo(typeof(IGalleryPlugin))))
                    samples.AddRange(((IGalleryPlugin)Activator.CreateInstance(type)!).Samples);
            }
            catch (Exception e) when (e is IOException or BadImageFormatException or ReflectionTypeLoadException or MissingMethodException or TypeLoadException or TargetInvocationException)
            {
                problem?.Invoke(Path.GetFileName(file), e.Message);
            }
        }
        return samples;
    }
}

/// <summary>Extracts the displayed code from the sample sources, between <c>// &lt;code id&gt;</c> and <c>// &lt;/code&gt;</c>.</summary>
public static partial class SampleSource
{
    private static readonly Lazy<Dictionary<string, string>> Snippets = new(Read);

    public static string Find(string id) => Snippets.Value.GetValueOrDefault(id, "");

    [GeneratedRegex(@"^[ \t]*// <code (?<id>[\w-]+)>\r?\n(?<body>.*?)^[ \t]*// </code>", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Marker();

    private static Dictionary<string, string> Read()
    {
        var result = new Dictionary<string, string>();
        var assembly = typeof(SampleSource).Assembly;
        foreach (string name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("samples/", StringComparison.Ordinal)))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            foreach (Match m in Marker().Matches(reader.ReadToEnd()))
            {
                string[] lines = m.Groups["body"].Value.ReplaceLineEndings("\n").TrimEnd().Split('\n');
                int indent = lines.Where(l => l.Trim().Length > 0).Min(l => l.Length - l.TrimStart().Length);
                result.Add(m.Groups["id"].Value, string.Join('\n', lines.Select(l => l.Length > indent ? l[indent..] : "")));
            }
        }
        return result;
    }

    private static readonly Lazy<ILookup<string, string>> Types = new(() =>
        typeof(SampleSource).Assembly.GetReferencedAssemblies().Where(a => a.Name!.StartsWith("Automotive.Net", StringComparison.Ordinal)).Select(Assembly.Load)
            .SelectMany(a => a.GetExportedTypes()).Where(t => t.Namespace is not null && !t.IsNested)
            .ToLookup(t => t.Name.Split('`')[0], t => t.Namespace!));

    [GeneratedRegex(@"\b[A-Z]\w+\b")]
    private static partial Regex Identifier();

    /// <summary>The using directives for the library types that a snippet names, plus those that supply extension methods.</summary>
    internal static string UsingsFor(string code)
    {
        var spaces = Identifier().Matches(code).SelectMany(m => Types.Value[m.Value]).ToHashSet();
        if (code.Contains(".Displacement(", StringComparison.Ordinal) || code.Contains(".Bmep(", StringComparison.Ordinal)) spaces.Add("Automotive.Net.Engine");
        if (code.Contains(".NominalEnergy(", StringComparison.Ordinal)) spaces.Add("Automotive.Net.EV");
        return string.Join('\n', spaces.Order().Select(s => $"using {s};"));
    }
}
