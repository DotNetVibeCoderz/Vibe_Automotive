using System.Globalization;
using Automotive.Net.Core;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;

namespace Automotive.Net.Gallery;

/// <summary>An area of work in the gallery, following the workspaces of the product design.</summary>
public sealed record Workspace(string Id, LocalizedText Name, LocalizedText Description)
{
    public static readonly Workspace
        Vehicle = new("vehicle", new("Vehicle designer", "Perancang kendaraan"), new("Dimensions, mass, parts and identity of a vehicle", "Dimensi, massa, komponen, dan identitas kendaraan")),
        Mechanical = new("mechanical", new("Mechanical", "Mekanikal"), new("Suspension, ride, structure and brakes", "Suspensi, kenyamanan, struktur, dan rem")),
        Engine = new("engine", new("Engine", "Mesin"), new("Combustion, performance maps and gearing", "Pembakaran, peta performa, dan rasio gigi")),
        Ev = new("ev", new("Electric drive", "Penggerak listrik"), new("Battery packs, charging, ageing and motors", "Baterai, pengisian daya, penuaan, dan motor")),
        Simulation = new("simulation", new("Simulation", "Simulasi"), new("Vehicle dynamics, drive cycles and sweeps", "Dinamika kendaraan, siklus berkendara, dan variasi parameter")),
        Diagnostics = new("diagnostics", new("Diagnostics", "Diagnostik"), new("Trouble codes, live data and CAN", "Kode masalah, data langsung, dan CAN")),
        Manufacturing = new("manufacturing", new("Manufacturing", "Manufaktur"), new("Lines, schedules, quality and traceability", "Lini, jadwal, kualitas, dan ketertelusuran")),
        Robotics = new("robotics", new("Robotics", "Robotika"), new("Robot reach, paths and weld cycles", "Jangkauan, lintasan, dan siklus las robot")),
        Ai = new("ai", new("AI", "AI"), new("Vision, prediction, forecasting and safe control", "Visi, prediksi, peramalan, dan kontrol aman")),
        Fleet = new("fleet", new("Fleet", "Armada"), new("Routes, maintenance and driver behaviour", "Rute, perawatan, dan perilaku pengemudi")),
        Workshop = new("workshop", new("Workshop", "Bengkel"), new("From complaint to service report", "Dari keluhan hingga laporan servis")),
        Market = new("market", new("Market", "Pasar"), new("Offers, finance, trade-in and sales", "Penawaran, pembiayaan, tukar tambah, dan penjualan"));

    public static IReadOnlyList<Workspace> All { get; } = [Vehicle, Mechanical, Engine, Ev, Simulation, Diagnostics, Manufacturing, Robotics, Ai, Fleet, Workshop, Market];
}

/// <summary>An input of a sample. The identifier is also the variable name in the displayed code.</summary>
public abstract record Parameter(string Id, LocalizedText Label)
{
    public abstract string Default { get; }
    /// <summary>The C# line that declares the parameter with a value.</summary>
    public abstract string Declare(string value);
    /// <summary>Returns a valid value: the input when it is acceptable, otherwise the nearest valid value or the default.</summary>
    public abstract string Normalize(string? value);
}

public sealed record NumberParameter(string Id, LocalizedText Label, double Min, double Max, double Step, double Value, string Unit = "") : Parameter(Id, Label)
{
    private bool IsInteger => Step % 1 == 0 && Min % 1 == 0;
    public override string Default => Text(Value);
    public override string Declare(string value) => $"{(IsInteger && Unit is "" ? "int" : "double")} {Id} = {value};{(Unit is "" ? "" : $" // {Unit}")}";
    public override string Normalize(string? value)
    {
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) || !double.IsFinite(v)) return Default;
        return Text(Math.Round(Min + Math.Round((Math.Clamp(v, Min, Max) - Min) / Step) * Step, 6));
    }
    private static string Text(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);
}

public sealed record ChoiceParameter(string Id, LocalizedText Label, IReadOnlyList<(string Value, LocalizedText Name)> Options, string Value, Func<string, string>? Code = null) : Parameter(Id, Label)
{
    public override string Default => Value;
    public override string Declare(string value) => $"var {Id} = {Code?.Invoke(value) ?? $"\"{value}\""};";
    public override string Normalize(string? value) => Options.Any(o => o.Value == value) ? value! : Default;

    public static ChoiceParameter Vehicle(Func<VehicleDefinition, bool>? filter = null, string? id = null)
    {
        var options = VehicleCatalog.All.Where(filter ?? (_ => true)).Select(v => (v.Id, new LocalizedText(v.Model, v.Model))).ToList();
        return new("vehicle", new("Vehicle", "Kendaraan"), options, id ?? options[0].Id, v => $"VehicleCatalog.Get(\"{v}\")");
    }

    /// <summary>Choice between the members of an enumeration.</summary>
    public static ChoiceParameter Of<T>(string id, LocalizedText label, T value, params (T Value, LocalizedText Name)[] options) where T : struct, Enum =>
        new(id, label, [.. options.Select(o => (o.Value.ToString(), o.Name))], value.ToString(), v => $"{typeof(T).Name}.{v}");
}

/// <summary>The chosen values of a run.</summary>
public sealed class SampleInput(GallerySample sample, IReadOnlyDictionary<string, string>? values = null, string language = "en")
{
    private readonly Dictionary<string, string> _values = sample.Parameters.ToDictionary(p => p.Id, p => p.Normalize(values?.GetValueOrDefault(p.Id)));

    public string Language => language;
    public string this[string id] => _values[id];
    public double Number(string id) => double.Parse(_values[id], CultureInfo.InvariantCulture);
    public int Integer(string id) => (int)Number(id);
    public T Choice<T>(string id) where T : struct, Enum => Enum.Parse<T>(_values[id]);
    public VehicleDefinition Vehicle => VehicleCatalog.Get(_values["vehicle"]);
    /// <summary>Selects the text for the current language.</summary>
    public string T(string en, string id) => language == "id" ? id : en;
}

public sealed record OutputMetric(string Label, string Value, string Unit = "");
public sealed record OutputTable(string Title, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);
/// <param name="Png">Encoded image.</param>
public sealed record OutputImage(string Description, byte[] Png, int Width, int Height, IReadOnlyList<ImageMark> Marks);
public sealed record ImageMark(string Label, int X, int Y, int Width, int Height);

public sealed record SampleOutput
{
    public IReadOnlyList<OutputMetric> Metrics { get; init; } = [];
    public IReadOnlyList<ChartModel> Charts { get; init; } = [];
    public IReadOnlyList<OutputTable> Tables { get; init; } = [];
    public SceneModel? Scene { get; init; }
    public OutputImage? Image { get; init; }
    /// <summary>A generated report in Markdown.</summary>
    public string? Document { get; init; }
    /// <summary>What the result means, or what the model leaves out.</summary>
    public string? Note { get; init; }
}

public sealed record GallerySample(string Id, Workspace Workspace, LocalizedText Title, LocalizedText Summary, IReadOnlyList<Parameter> Parameters,
    Func<SampleInput, CancellationToken, Task<SampleOutput>> Run)
{
    /// <summary>Displayed code without parameter declarations. Built-in samples take it from the source that runs.</summary>
    public string? Code { get; init; }

    public SampleInput Input(IReadOnlyDictionary<string, string>? values = null, string language = "en") => new(this, values, language);

    /// <summary>Complete, runnable C# for the current parameter values.</summary>
    public string CodeFor(SampleInput input)
    {
        string body = Code ?? SampleSource.Find(Id);
        string declarations = string.Join('\n', Parameters.Select(p => p.Declare(input[p.Id])));
        if (body.Contains("language)", StringComparison.Ordinal)) declarations += $"\nstring language = \"{input.Language}\";";
        return $"{SampleSource.UsingsFor(body + declarations)}\n\n{(declarations is "" ? "" : declarations + "\n\n")}{body}";
    }
}

/// <summary>Adds samples to both galleries. Put the compiled assembly in the <c>plugins</c> folder.</summary>
public interface IGalleryPlugin
{
    IEnumerable<GallerySample> Samples { get; }
}
