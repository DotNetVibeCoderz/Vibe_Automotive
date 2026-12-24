using System.Globalization;
using System.Reflection;
using Automotive.Net;
using Automotive.Net.Adapters.Anthropic;
using Automotive.Net.Adapters.CAD;
using Automotive.Net.AI;
using Automotive.Net.Core;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Gallery;
using Automotive.Net.Simulation;
using Automotive.Net.Simulation.Replay;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.OutputEncoding = System.Text.Encoding.UTF8;
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
try { return await Commands.RunAsync(new Arguments(args), stop.Token); }
catch (UsageException e) { Console.Error.WriteLine(e.Message); return 2; }
catch (OperationCanceledException) { Console.Error.WriteLine("Stopped."); return 130; }
catch (Exception e) when (e is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or KeyNotFoundException or FormatException or NotSupportedException or LanguageModelException or global::Anthropic.Exceptions.AnthropicException) { Console.Error.WriteLine(e.Message); return 1; }

/// <summary>A mistake in the command line. The message says how to correct it.</summary>
internal sealed class UsageException(string message) : Exception(message);

/// <summary>Positional words and <c>--name value</c> options. An option without a value is a switch.</summary>
internal sealed class Arguments
{
    private readonly List<string> _words = [];
    private readonly Dictionary<string, string?> _options = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _used = new(StringComparer.OrdinalIgnoreCase);

    public Arguments(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal)) { _words.Add(args[i]); continue; }
            string name = args[i][2..];
            // A negative number is a value, not an option.
            bool hasValue = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
            if (!_options.TryAdd(name, hasValue && !Commands.Switches.Contains(name) ? args[++i] : null)) throw new UsageException($"--{name} is given twice.");
        }
    }

    public string? Word(int index) => index < _words.Count ? _words[index] : null;
    public bool Has(string name) { _used.Add(name); return _options.ContainsKey(name); }
    public string? Text(string name)
    {
        _used.Add(name);
        return !_options.TryGetValue(name, out string? v) ? null : v ?? throw new UsageException($"--{name} needs a value.");
    }
    public double Number(string name, double fallback) => Text(name) is not { } t ? fallback
        : double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v) ? v : throw new UsageException($"--{name} needs a number, not '{t}'.");
    public T Choice<T>(string name, T fallback) where T : struct, Enum => Text(name) is not { } t ? fallback
        : Enum.TryParse(t, true, out T v) && Enum.IsDefined(v) ? v : throw new UsageException($"--{name} accepts {string.Join(", ", Enum.GetNames<T>())}.");
    /// <summary>Stops when an option was not used, so that typing errors do not go unnoticed.</summary>
    public void Done()
    {
        if (_options.Keys.FirstOrDefault(k => !_used.Contains(k)) is { } unknown) throw new UsageException($"Unknown option --{unknown}. Run 'automotive help' for the options.");
    }
}

internal static class Commands
{
    internal static readonly HashSet<string> Switches = new(StringComparer.OrdinalIgnoreCase) { "json", "code", "help", "version" };

    public static Task<int> RunAsync(Arguments a, CancellationToken token) => a.Has("version") ? Done(() => Console.WriteLine(Version)) : a.Has("help") ? Done(Help) : a.Word(0) switch
    {
        null or "help" => Done(Help),
        "vehicles" => Done(() => Vehicles(a)),
        "simulate" => Done(() => Simulate(a, token)),
        "vin" => Done(() => ReadVin(a)),
        "dtc" => Done(() => Explain(a)),
        "scan" => ScanAsync(a, token),
        "samples" => Done(() => Samples(a)),
        "run" => RunSampleAsync(a, token),
        "export-cad" => Done(() => Export(a)),
        var other => throw new UsageException($"There is no command '{other}'. Run 'automotive help' for the list."),
    };

    private static string Version => typeof(Commands).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];
    private static Task<int> Done(Action action) { action(); return Task.FromResult(0); }

    private static void Help() => Console.WriteLine($"""
        Automotive.Net {Version}

        automotive vehicles [id] [--json]         List the vehicle catalogue or show one vehicle
        automotive simulate <id>                  Simulate a vehicle
            --test lane-change|acceleration|cycle|cruise   default cycle
            --cycle Urban|ExtraUrban|NEDC  --speed km/h  --friction 0-1  --payload kg
            --csv file  --save file.amrun  --json
        automotive vin <vin>                      Check and read a VIN
        automotive dtc <code> [--lang id]         Explain a trouble code, for example P0301
        automotive scan                           Scan a virtual vehicle
            --fault CylinderOneMisfire|Overheating|WeakAlternator|VacuumLeak|CatalystAging|WheelSpeedSensor|None
            --report file.md|file.html  --lang id
            --explain offline|claude|azure|deepseek|local   rank likely causes
            --complaint "text"
        automotive samples                        List the gallery samples
        automotive run <sample> [--input value]   Run a sample with its inputs, for example
            automotive run charging --charger 150 --chart charging.svg
            --code  --json  --chart file.svg  --lang id
        automotive export-cad <id> <file>         Write vehicle geometry as .step, .stl, .glb, .obj or .3mf

        Language models read their credentials from the environment. See docs/en/cli.md.
        {AutomotiveNet.Credits}
        """);

    private static VehicleDefinition Vehicle(string? id) =>
        id is null ? throw new UsageException("Give a vehicle id. Run 'automotive vehicles' for the list.")
        : VehicleCatalog.All.FirstOrDefault(v => v.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) ?? throw new UsageException($"There is no vehicle '{id}'. Run 'automotive vehicles' for the list.");

    private static void Vehicles(Arguments a)
    {
        bool json = a.Has("json"); a.Done();
        if (a.Word(1) is { } id)
        {
            var v = Vehicle(id);
            if (json) { Console.WriteLine(AutomotiveJson.Serialize(v)); return; }
            Table(["Property", "Value"], [["Name", v.DisplayName], ["Category", $"{v.Category}"], ["Powertrain", $"{v.Powertrain}"], ["Length", $"{v.Dimensions.OverallLength.Millimeters:0} mm"], ["Wheelbase", $"{v.Dimensions.Wheelbase.Millimeters:0} mm"], ["Curb mass", $"{v.Mass.Curb.Kilograms:0} kg"], ["Gross mass", $"{v.Mass.MaxGross.Kilograms:0} kg"], ["Drag coefficient", $"{v.Aero.DragCoefficient:0.00}"], ["Tyres", v.Tires.Size]]);
        }
        else if (json) Console.WriteLine(AutomotiveJson.Serialize(VehicleCatalog.All));
        else Table(["Id", "Name", "Powertrain", "Curb mass (kg)"], VehicleCatalog.All.Select(v => (string[])[v.Id, v.DisplayName, $"{v.Powertrain}", $"{v.Mass.Curb.Kilograms:0}"]));
    }

    private static void Simulate(Arguments a, CancellationToken token)
    {
        var v = Vehicle(a.Word(1));
        string test = a.Text("test") ?? "cycle", cycle = a.Text("cycle") ?? "Urban";
        double friction = a.Number("friction", 1), payload = a.Number("payload", 75);
        if (friction is <= 0 or > 1.2) throw new UsageException("--friction must be above 0 and at most 1.2.");
        var scenario = test switch
        {
            "lane-change" => VehicleScenario.DoubleLaneChange(v, a.Number("speed", 80), friction),
            "acceleration" => VehicleScenario.AccelerationAndBraking(v, a.Number("speed", 100)) with { Road = new FlatRoad(friction) },
            "cruise" => VehicleScenario.Cruise(v, a.Number("speed", 90)) with { Road = new FlatRoad(friction) },
            "cycle" => VehicleScenario.FollowCycle(v, cycle.ToLowerInvariant() switch { "urban" => DriveCycles.Urban, "extraurban" => DriveCycles.ExtraUrban, "nedc" => DriveCycles.Nedc, _ => throw new UsageException("--cycle accepts Urban, ExtraUrban or NEDC.") }),
            _ => throw new UsageException("--test accepts lane-change, acceleration, cycle or cruise."),
        } with { PayloadKg = payload };
        string? csv = a.Text("csv"), save = a.Text("save"); bool json = a.Has("json"); a.Done();
        var run = new SimulationRunner().Run(scenario, token);
        if (run.Status == SimulationStatus.Failed) throw new InvalidOperationException($"The simulation failed: {run.Error}");
        if (csv is not null) { using var w = new StreamWriter(csv); run.Signals.WriteCsv(w); }
        if (save is not null) RunFile.Save(save, run);
        if (json) { Console.WriteLine(AutomotiveJson.Serialize(new { run.RunId, run.ScenarioName, run.VehicleId, run.Engine, Status = run.Status.ToString(), run.Metrics })); return; }
        Console.WriteLine($"{run.ScenarioName}, {v.DisplayName}");
        Table(["Result", "Value", "Unit"], run.Metrics.Select(m => (string[])[m.Name, $"{m.Value:0.00}", m.Unit]));
        foreach (string file in new[] { csv, save }.OfType<string>()) Console.WriteLine($"Saved {file}");
    }

    private static void ReadVin(Arguments a)
    {
        a.Done();
        if (!Vin.TryParse(a.Word(1), out var vin)) throw new UsageException("A VIN has 17 letters and digits, without I, O and Q.");
        Table(["Part", "Value"], [["Manufacturer", vin.Wmi], ["Region", vin.Region], ["Model year", $"{vin.ModelYear(DateTime.UtcNow.Year + 1)?.ToString() ?? "unknown"}"], ["Serial", vin.Value[11..]], ["Check digit", vin.HasValidCheckDigit ? "correct" : "wrong, or not used by this manufacturer"]]);
    }

    private static string Language(Arguments a) => a.Text("lang") switch { null or "en" => "en", "id" => "id", _ => throw new UsageException("--lang accepts en or id.") };

    private static void Explain(Arguments a)
    {
        string language = Language(a); a.Done();
        if (!DtcCode.TryParse(a.Word(1), out var code)) throw new UsageException("Give a trouble code such as P0301, C0035 or U0100.");
        var k = DtcKnowledgeBase.Default.Describe(code);
        Console.WriteLine($"{code.Code}: {k.Title.Get(language)} ({k.Severity})");
        foreach (var (title, items) in new[] { (language == "id" ? "Kemungkinan penyebab" : "Possible causes", k.Causes), (language == "id" ? "Pemeriksaan" : "Checks", k.Checks) })
            if (items.Count > 0) { Console.WriteLine(title); foreach (var i in items) Console.WriteLine($"  - {i.Get(language)}"); }
    }

    private static async Task<int> ScanAsync(Arguments a, CancellationToken token)
    {
        string language = Language(a);
        var fault = a.Choice("fault", VirtualFault.CylinderOneMisfire);
        string? report = a.Text("report"), explain = a.Text("explain"), complaint = a.Text("complaint"); a.Done();
        var model = explain is null or "offline" ? null : Model(explain);
        await using var link = new SimulatedDiagnosticLink(new VirtualVehicle(Vin.Create("MHK", "GR15S", 2026, "J000123")).Inject(fault));
        var session = await new DiagnosticService().ScanAsync(link, OperationContext.Simulated("cli"), "virtual", cancellationToken: token);
        if (report is null && explain is null) Console.WriteLine(DiagnosticReport.ToMarkdown(session, language: language));
        else if (report is not null)
        {
            await File.WriteAllTextAsync(report, report.EndsWith(".html", StringComparison.OrdinalIgnoreCase) ? DiagnosticReport.ToHtml(session, language: language) : DiagnosticReport.ToMarkdown(session, language: language), token);
            Console.WriteLine($"Saved {report}");
        }
        if (explain is null) return 0;
        if (model is { SendsDataToService: true }) Console.Error.WriteLine($"Sending trouble codes and live data, without the VIN, to {model.Name}.");
        var advice = await new DiagnosticAssistant(model).ExplainAsync(session, complaint, language, token);
        Console.WriteLine($"{advice.Summary}\nSafe to drive: {(advice.SafeToDrive ? "yes" : "no")}. Source: {advice.Source}");
        foreach (var h in advice.Hypotheses)
        {
            Console.WriteLine($"\n{h.Confidence:0%}  {h.Cause}  [{string.Join(", ", h.Evidence)}]");
            foreach (string c in h.Checks) Console.WriteLine($"      - {c}");
        }
        foreach (string w in advice.Warnings) Console.Error.WriteLine($"Warning: {w}");
        Console.WriteLine($"\n{DiagnosticAdvice.Disclaimer}");
        return 0;
    }

    private static ILanguageModel Model(string name)
    {
        static string Env(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } v ? v : throw new UsageException($"Set the environment variable {key} first.");
        static string? Maybe(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } v ? v : null;
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        return name.ToLowerInvariant() switch
        {
            "claude" => new ClaudeModel(Maybe("AUTOMOTIVE_CLAUDE_MODEL") ?? ClaudeModel.DefaultModel),
            "azure" => OpenAiCompatibleModel.Azure(http, new Uri(Env("AZURE_OPENAI_ENDPOINT")), Env("AZURE_OPENAI_DEPLOYMENT"), Env("AZURE_OPENAI_API_KEY")),
            "deepseek" => OpenAiCompatibleModel.DeepSeek(http, Maybe("DEEPSEEK_MODEL") ?? "deepseek-v4-flash", Env("DEEPSEEK_API_KEY")),
            "local" => OpenAiCompatibleModel.Local(http, new Uri(Maybe("AUTOMOTIVE_LOCAL_URL") ?? "http://localhost:11434/v1/"), Env("AUTOMOTIVE_LOCAL_MODEL")),
            _ => throw new UsageException("--explain accepts offline, claude, azure, deepseek or local."),
        };
    }

    private static void Samples(Arguments a)
    {
        string language = Language(a); a.Done();
        Table(["Sample", "Title", "Inputs"], new GalleryCatalog().All.Select(s => (string[])[s.Id, s.Title.Get(language), string.Join(" ", s.Parameters.Select(p => "--" + p.Id))]));
    }

    private static async Task<int> RunSampleAsync(Arguments a, CancellationToken token)
    {
        string id = a.Word(1) ?? throw new UsageException("Give a sample. Run 'automotive samples' for the list.");
        var sample = new GalleryCatalog().Find(id) ?? throw new UsageException($"There is no sample '{id}'. Run 'automotive samples' for the list.");
        string language = Language(a);
        var values = new Dictionary<string, string>();
        foreach (var p in sample.Parameters)
        {
            if (a.Text(p.Id) is not { } text) continue;
            string value = p.Normalize(text);
            bool same = p is NumberParameter ? double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double wanted) && Math.Abs(wanted - double.Parse(value, CultureInfo.InvariantCulture)) < 1e-9 : value == text;
            if (!same) throw new UsageException(p switch
            {
                NumberParameter n => $"--{p.Id} accepts {n.Min} to {n.Max} in steps of {n.Step}.",
                ChoiceParameter c => $"--{p.Id} accepts {string.Join(", ", c.Options.Select(o => o.Value))}.",
                _ => $"--{p.Id} does not accept '{text}'.",
            });
            values[p.Id] = value;
        }
        bool json = a.Has("json"), code = a.Has("code"); string? chart = a.Text("chart"); a.Done();
        var input = sample.Input(values, language);
        if (code) { Console.WriteLine(sample.CodeFor(input)); return 0; }
        // Samples may print; keep that away from the result.
        var console = Console.Out;
        Console.SetOut(TextWriter.Null);
        SampleOutput o;
        try { o = await sample.Run(input, token); } finally { Console.SetOut(console); }
        if (chart is not null)
        {
            if (o.Charts.Count is 0) throw new InvalidOperationException("This sample has no chart.");
            for (int i = 0; i < o.Charts.Count; i++)
            {
                string file = i == 0 ? chart : Path.ChangeExtension(chart, null) + $"-{i + 1}" + Path.GetExtension(chart);
                await File.WriteAllTextAsync(file, SvgChart.Render(o.Charts[i]), token);
                Console.Error.WriteLine($"Saved {file}");
            }
        }
        if (json) { Console.WriteLine(AutomotiveJson.Serialize(new { sample = sample.Id, o.Metrics, o.Tables, o.Note })); return 0; }
        Console.WriteLine(sample.Title.Get(language));
        Table(["Result", "Value"], o.Metrics.Select(m => (string[])[m.Label, $"{m.Value} {m.Unit}".TrimEnd()]));
        if (o.Document is not null) Console.WriteLine("\n" + o.Document);
        foreach (var t in o.Tables.Where(t => t.Rows.Count > 0)) { Console.WriteLine($"\n{t.Title}"); Table([.. t.Columns], t.Rows.Select(r => r.ToArray())); }
        if (o.Note is not null) Console.WriteLine($"\n{o.Note}");
        return 0;
    }

    private static void Export(Arguments a)
    {
        var v = Vehicle(a.Word(1)); a.Done();
        string file = a.Word(2) ?? throw new UsageException("Give an output file, for example sedan.step.");
        CadExport.ToCad(v).Save(file);
        Console.WriteLine($"Saved {file} ({new FileInfo(file).Length / 1024.0:0} kB)");
    }

    private static void Table(string[] head, IEnumerable<string[]> rows)
    {
        List<string[]> all = [head, .. rows];
        int[] widths = [.. Enumerable.Range(0, head.Length).Select(c => Math.Min(70, all.Max(r => r[c].Length)))];
        for (int i = 0; i < all.Count; i++)
        {
            Console.WriteLine("  " + string.Join("  ", all[i].Select((cell, c) => c == head.Length - 1 ? cell : cell.PadRight(widths[c]))));
            if (i == 0) Console.WriteLine("  " + string.Join("  ", widths.Select(w => new string('-', w))));
        }
    }
}
