// Writes docs/api from the compiled assemblies and their XML comments:
//   dotnet run --project tools/Automotive.Net.ApiDocs -- docs/api
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

string output = args.Length > 0 ? args[0] : "docs/api";
Directory.CreateDirectory(output);
var index = new StringBuilder("# API reference\n\nPublic types of every package, generated from the XML comments.\n\n| Package | Types |\n|---|---|\n");
foreach (string dll in Directory.GetFiles(AppContext.BaseDirectory, "Automotive.Net.*.dll").Order(StringComparer.Ordinal))
{
    string name = Path.GetFileNameWithoutExtension(dll);
    if (name == "Automotive.Net.ApiDocs") continue;
    var xml = File.Exists(Path.ChangeExtension(dll, ".xml")) ? XDocument.Load(Path.ChangeExtension(dll, ".xml")).Descendants("member").ToDictionary(m => (string)m.Attribute("name")!) : [];
    string Summary(string id) => xml.TryGetValue(id, out var m) && m.Element("summary") is { } s ? Text(s) : "";
    var types = Assembly.LoadFrom(dll).GetExportedTypes().OrderBy(t => t.FullName, StringComparer.Ordinal).ToList();
    if (types.Count == 0) continue;
    var page = new StringBuilder($"# {name}\n\n[All packages](README.md)\n");
    foreach (var t in types)
    {
        string id = t.FullName!.Replace('+', '.');
        bool record = t.GetMethod("<Clone>$") is not null;
        string kind = t.IsEnum ? "enum" : t.IsInterface ? "interface" : t.IsValueType ? "struct" : record ? "record" : t.IsAbstract && t.IsSealed ? "static class" : t.IsAbstract ? "abstract class" : "class";
        page.Append($"\n## {Name(t).Replace("<", "\\<")}\n\n`{kind}` in `{t.Namespace}`\n");
        if (Summary("T:" + id) is { Length: > 0 } summary) page.Append($"\n{summary}\n");
        const BindingFlags Own = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        if (t.IsEnum) { page.Append($"\nValues: {string.Join(", ", Enum.GetNames(t).Select(n => $"`{n}`"))}\n"); continue; }
        var rows = new List<(string Signature, string Summary)>();
        foreach (var c in t.GetConstructors(Own).Where(c => !(record && c.GetParameters() is [{ } p] && p.ParameterType == t)))
            if (c.GetParameters().Length > 0) rows.Add(($"new {Name(t)}({Parameters(c)})", Summary(Id("M:" + id + ".#ctor", c))));
        foreach (var f in t.GetFields(Own)) rows.Add(($"{Name(f.FieldType)} {f.Name}", Summary($"F:{id}.{f.Name}")));
        foreach (var p in t.GetProperties(Own).Where(p => p.Name != "EqualityContract")) rows.Add(($"{Name(p.PropertyType)} {(p.GetIndexParameters() is { Length: > 0 } i ? $"this[{string.Join(", ", i.Select(x => Name(x.ParameterType) + " " + x.Name))}]" : p.Name)}", Summary($"P:{id}.{p.Name}")));
        foreach (var m in t.GetMethods(Own).Where(m => !m.IsSpecialName && !m.Name.Contains('<') && m.GetBaseDefinition().DeclaringType != typeof(object) && m.Name is not ("Equals" or "Deconstruct")))
            rows.Add(($"{Name(m.ReturnType)} {m.Name}{(m.IsGenericMethod ? $"<{string.Join(", ", m.GetGenericArguments().Select(Name))}>" : "")}({Parameters(m)})", Summary(Id($"M:{id}.{m.Name}{(m.IsGenericMethod ? "``" + m.GetGenericArguments().Length : "")}", m))));
        if (rows.Count == 0) continue;
        page.Append("\n| Member | Description |\n|---|---|\n");
        foreach (var (signature, text) in rows) page.Append($"| `{signature.Replace("|", "\\|")}` | {text.Replace("|", "\\|")} |\n");
    }
    File.WriteAllText(Path.Combine(output, name + ".md"), page.ToString());
    index.Append($"| [{name}]({name}.md) | {types.Count} |\n");
}
File.WriteAllText(Path.Combine(output, "README.md"), index + "\nCreated by Gravicode Studios, led by Kang Fadhil. Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.\n");

static string Text(XElement e) => Regex.Replace(string.Concat(e.Nodes().Select(n => n switch
{
    XText t => t.Value,
    XElement x when x.Attribute("cref") is { } c => $"`{c.Value.Split('(')[0].Split('.')[^1].Split(':')[^1]}`",
    XElement x when x.Attribute("name") is { } p => $"`{p.Value}`",
    XElement x => $"`{x.Value}`",
    _ => "",
})), @"\s+", " ").Trim().Replace("<", "\\<");

static string Parameters(MethodBase m) => string.Join(", ", m.GetParameters().Select(p => $"{Name(p.ParameterType)} {p.Name}{(p.HasDefaultValue ? " = " + (p.DefaultValue switch { null => "default", string s => $"\"{s}\"", bool b => b ? "true" : "false", var v => Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) }) : "")}"));

static string Name(Type t)
{
    if (t.IsByRef) return "ref " + Name(t.GetElementType()!);
    if (t.IsArray) return Name(t.GetElementType()!) + "[]";
    if (Nullable.GetUnderlyingType(t) is { } inner) return Name(inner) + "?";
    string name = t.FullName switch { "System.Double" => "double", "System.Int32" => "int", "System.String" => "string", "System.Boolean" => "bool", "System.Void" => "void", "System.Object" => "object", "System.Int64" => "long", "System.Single" => "float", "System.Byte" => "byte", "System.UInt32" => "uint", "System.Decimal" => "decimal", _ => t.Name };
    return t.IsGenericType ? $"{name.Split('`')[0]}<{string.Join(", ", t.GetGenericArguments().Select(Name))}>" : name;
}

// Member identifier as the compiler writes it.
static string Id(string start, MethodBase m)
{
    static string Of(Type t) => t.IsByRef ? Of(t.GetElementType()!) + "@" : t.IsArray ? Of(t.GetElementType()!) + "[]"
        : t.IsGenericMethodParameter ? "``" + t.GenericParameterPosition : t.IsGenericParameter ? "`" + t.GenericParameterPosition
        : t.IsGenericType ? $"{t.GetGenericTypeDefinition().FullName!.Split('`')[0].Replace('+', '.')}{{{string.Join(",", t.GetGenericArguments().Select(Of))}}}" : t.FullName!.Replace('+', '.');
    return m.GetParameters() is { Length: > 0 } p ? $"{start}({string.Join(",", p.Select(x => Of(x.ParameterType)))})" : start;
}
