using Automotive.Net.Gallery;
using Automotive.Net.Visualization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Automotive.Net.Gallery.Tests;

public class GalleryTests
{
    private static readonly GalleryCatalog Catalog = new();
    public static TheoryData<string> Ids => [.. Catalog.All.Select(s => s.Id)];

    private static readonly MetadataReference[] References =
        [.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p))];

    [Fact]
    public void Every_workspace_has_samples() => Assert.Equal(Workspace.All, Catalog.Workspaces);

    /// <summary>What visitors copy must compile as it is.</summary>
    [Theory, MemberData(nameof(Ids))]
    public void Displayed_code_compiles(string id)
    {
        var sample = Catalog.Find(id)!;
        string code = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Threading.Tasks;\n" + sample.CodeFor(sample.Input());
        var compilation = CSharpCompilation.Create("sample", [CSharpSyntaxTree.ParseText(code)], References, new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));
        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.True(errors.Count == 0, string.Join('\n', errors.Take(5)) + "\n\n" + code);
    }

    [Theory, MemberData(nameof(Ids))]
    public async Task Sample_runs_over_its_whole_input_range(string id)
    {
        var sample = Catalog.Find(id)!;
        var sets = new List<Dictionary<string, string>> { new() };
        foreach (var p in sample.Parameters)
        {
            IEnumerable<string> values = p switch { NumberParameter n => [n.Normalize("-1e9"), n.Normalize("1e9")], ChoiceParameter c => c.Options.Select(o => o.Value), _ => [] };
            sets.AddRange(values.Select(v => new Dictionary<string, string> { [p.Id] = v }));
        }
        foreach (var set in sets)
        foreach (string language in set.Count == 0 ? ["en", "id"] : new[] { "en" })
        {
            var output = await sample.Run(sample.Input(set, language), TestContext);
            string at = string.Join(", ", set.Select(p => $"{p.Key}={p.Value}"));
            Assert.NotEmpty(output.Metrics);
            Assert.All(output.Metrics, m => Assert.False(m.Value.Contains("NaN") || m.Value.Contains("Infinity"), $"{m} at {at}"));
            foreach (var chart in output.Charts)
            {
                Assert.All(chart.Series, s => Assert.True(s.X.Count == s.Y.Count && s.Y.All(double.IsFinite), $"{chart.Title}/{s.Name} at {at}"));
                Assert.DoesNotContain("NaN", SvgChart.Render(chart));
                Assert.True(chart.Series.All(s => s.Slot is >= 0 and < 4), chart.Title);
            }
            Assert.All(output.Tables, t => Assert.All(t.Rows, r => Assert.Equal(t.Columns.Count, r.Count)));
            if (output.Scene is { } scene) Assert.InRange(scene.ToJson().Length, 1000, 6_000_000);
        }
    }

    private static CancellationToken TestContext => CancellationToken.None;

    [Fact]
    public void Inputs_are_normalised()
    {
        var sample = Catalog.Find("lane-change")!;
        var input = sample.Input(new Dictionary<string, string> { ["speed"] = "9999", ["vehicle"] = "../secret", ["grip"] = "NaN" });
        Assert.Equal(130, input.Number("speed")); Assert.Equal(1, input.Number("grip"));
        Assert.Equal(Vehicles.VehicleCatalog.Sedan, input.Vehicle);
    }

    [Fact]
    public void Broken_plugin_is_reported_and_skipped()
    {
        string folder = Directory.CreateTempSubdirectory("plugins").FullName;
        File.WriteAllText(Path.Combine(folder, "broken.dll"), "not an assembly");
        var problems = new List<string>();
        Assert.Empty(GalleryCatalog.LoadPlugins(folder, (file, _) => problems.Add(file)));
        Assert.Equal(["broken.dll"], problems);
    }
}
