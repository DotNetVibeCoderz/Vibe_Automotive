using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Automotive.Net.Gallery.Tests;

public partial class DocumentationTests
{
    private static readonly string Root = Path.GetFullPath(typeof(DocumentationTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == "Repository").Value!);
    private static string[] Pages => [.. Directory.GetFiles(Root, "*.md").Where(f => Path.GetFileName(f) is not ("solution-design.md" or "CLAUDE.md" or "Progress.md")), .. Directory.GetFiles(Path.Combine(Root, "docs"), "*.md", SearchOption.AllDirectories), Path.Combine(Root, "assets/PACKAGE.md")];

    [GeneratedRegex("```csharp\r?\n(.*?)```", RegexOptions.Singleline)] private static partial Regex CodeBlock();
    [GeneratedRegex(@"\]\((?!https?:|#)([^)#]+)[^)]*\)|src=""(?!https?:)([^""]+)""")] private static partial Regex Link();

    [Fact]
    public void Code_in_the_guides_compiles()
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p)).ToArray();
        var seen = new HashSet<string>(); var problems = new List<string>();
        foreach (string page in Pages)
        foreach (Match block in CodeBlock().Matches(File.ReadAllText(page)))
        {
            string code = block.Groups[1].Value;
            if (!seen.Add(code)) continue;
            var kind = code.Contains("public sealed class", StringComparison.Ordinal) ? OutputKind.DynamicallyLinkedLibrary : OutputKind.ConsoleApplication;
            var compilation = CSharpCompilation.Create("doc", [CSharpSyntaxTree.ParseText("using System;\nusing System.Collections.Generic;\nusing System.IO;\nusing System.Linq;\nusing System.Threading.Tasks;\n" + code)], references, new CSharpCompilationOptions(kind, nullableContextOptions: NullableContextOptions.Enable));
            problems.AddRange(compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => $"{Path.GetRelativePath(Root, page)}: {d}"));
        }
        Assert.True(seen.Count >= 10); Assert.Empty(problems);
    }

    [Fact]
    public void Links_and_images_exist() => Assert.Empty(Pages.SelectMany(page => Link().Matches(File.ReadAllText(page))
        .Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value)
        .Where(target => !Path.Exists(Path.Combine(Path.GetDirectoryName(page)!, target))).Select(target => $"{Path.GetRelativePath(Root, page)}: {target}")));
}
