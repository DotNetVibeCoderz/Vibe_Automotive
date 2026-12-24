using System.Text.RegularExpressions;

namespace Automotive.Net.Gallery;

public enum CodeKind { Plain, Keyword, Type, Text, Number, Comment }

/// <summary>Splits C# into coloured spans. It covers what the samples use, not the whole language.</summary>
public static partial class CodeHighlighter
{
    [GeneratedRegex("""(?<c>//[^\n]*)|(?<s>\$?"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])')|(?<n>\b\d[\d_]*(?:\.\d+)?(?:e[+-]?\d+)?m?\b)|(?<k>\b(?:using|var|new|await|foreach|for|in|if|else|is|and|or|not|null|true|false|return|double|int|string|bool|byte|out|with|switch|continue|static|namespace|public|void|class)\b)|(?<t>\b[A-Z]\w*\b(?!\s*[(:=,}]|\s*=>)(?=[\s.<>\[\]?)]))""", RegexOptions.ExplicitCapture)]
    private static partial Regex Token();

    public static IEnumerable<(string Text, CodeKind Kind)> Split(string code)
    {
        int at = 0;
        foreach (Match m in Token().Matches(code))
        {
            // Members after a dot are not types.
            bool member = m.Groups["t"].Success && m.Index > 0 && code[m.Index - 1] == '.';
            var kind = m.Groups["c"].Success ? CodeKind.Comment : m.Groups["s"].Success ? CodeKind.Text : m.Groups["n"].Success ? CodeKind.Number : m.Groups["k"].Success ? CodeKind.Keyword : member ? CodeKind.Plain : CodeKind.Type;
            if (kind == CodeKind.Plain) continue;
            if (m.Index > at) yield return (code[at..m.Index], CodeKind.Plain);
            yield return (m.Value, kind);
            at = m.Index + m.Length;
        }
        if (at < code.Length) yield return (code[at..], CodeKind.Plain);
    }
}
