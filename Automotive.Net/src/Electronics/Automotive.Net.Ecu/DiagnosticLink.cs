using System.Text.Json;
using System.Text.Json.Serialization;
using Automotive.Net.Core;

namespace Automotive.Net.Ecu;

/// <summary>A five-character trouble code such as P0301 (SAE J2012).</summary>
[JsonConverter(typeof(DtcCodeJsonConverter))]
public readonly record struct DtcCode : IComparable<DtcCode>
{
    private DtcCode(ushort raw) => Raw = raw;

    /// <summary>The two-byte OBD-II representation.</summary>
    public ushort Raw { get; }

    /// <summary>P powertrain, C chassis, B body, U network.</summary>
    public char System => "PCBU"[Raw >> 14];
    public bool IsManufacturerSpecific => (Raw >> 12 & 3) is 1;
    public string Code => $"{System}{Raw >> 12 & 3}{Raw & 0xFFF:X3}";

    public static DtcCode FromRaw(ushort raw) => new(raw);

    public static DtcCode Parse(string text) => TryParse(text, out var c) ? c : throw new FormatException($"'{text}' is not a trouble code like P0301.");

    public static bool TryParse(string? text, out DtcCode code)
    {
        code = default;
        var t = text?.Trim().ToUpperInvariant();
        if (t is not { Length: 5 } || "PCBU".IndexOf(t[0]) is var s && s < 0 || t[1] is < '0' or > '3') return false;
        if (!ushort.TryParse(t.AsSpan(2), global::System.Globalization.NumberStyles.HexNumber, null, out var low)) return false;
        code = new((ushort)(s << 14 | (t[1] - '0') << 12 | low));
        return true;
    }

    public int CompareTo(DtcCode other) => string.CompareOrdinal(Code, other.Code);
    public override string ToString() => Code;
}

internal sealed class DtcCodeJsonConverter : JsonConverter<DtcCode>
{
    public override DtcCode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => DtcCode.Parse(reader.GetString()!);
    public override void Write(Utf8JsonWriter writer, DtcCode value, JsonSerializerOptions options) => writer.WriteStringValue(value.Code);
}

/// <summary>Whether a code was detected once or has matured.</summary>
public enum DtcState { Pending, Confirmed, Permanent }

public sealed record TroubleCode(DtcCode Code, DtcState State, string Ecu = "ECM");

/// <summary>Standard live values. The numeric value is the OBD-II mode 01 PID.</summary>
public enum LiveValue : byte
{
    EngineLoad = 0x04, CoolantTemperature = 0x05, IntakePressure = 0x0B, EngineRpm = 0x0C, VehicleSpeed = 0x0D, IntakeTemperature = 0x0F,
    MassAirFlow = 0x10, ThrottlePosition = 0x11, RunTime = 0x1F, FuelLevel = 0x2F, ModuleVoltage = 0x42, AmbientTemperature = 0x46, OilTemperature = 0x5C, FuelRate = 0x5E,
}

/// <summary>Display names and normal ranges for warm-engine operation.</summary>
public static class LiveValues
{
    public static (LocalizedText Name, string Unit, double NormalMin, double NormalMax) Describe(this LiveValue v) => v switch
    {
        LiveValue.EngineLoad => (new("Engine load", "Beban mesin"), "%", 0, 95),
        LiveValue.CoolantTemperature => (new("Coolant temperature", "Suhu pendingin"), "°C", 70, 108),
        LiveValue.IntakePressure => (new("Intake manifold pressure", "Tekanan intake manifold"), "kPa", 20, 110),
        LiveValue.EngineRpm => (new("Engine speed", "Putaran mesin"), "rpm", 600, 6500),
        LiveValue.VehicleSpeed => (new("Vehicle speed", "Kecepatan kendaraan"), "km/h", 0, 200),
        LiveValue.IntakeTemperature => (new("Intake air temperature", "Suhu udara masuk"), "°C", -20, 65),
        LiveValue.MassAirFlow => (new("Mass air flow", "Aliran massa udara"), "g/s", 1.5, 200),
        LiveValue.ThrottlePosition => (new("Throttle position", "Posisi throttle"), "%", 0, 100),
        LiveValue.RunTime => (new("Run time", "Waktu operasi"), "s", 0, 65535),
        LiveValue.FuelLevel => (new("Fuel level", "Level bahan bakar"), "%", 10, 100),
        LiveValue.ModuleVoltage => (new("Module voltage", "Tegangan modul"), "V", 13.0, 14.9),
        LiveValue.AmbientTemperature => (new("Ambient temperature", "Suhu sekitar"), "°C", -30, 50),
        LiveValue.OilTemperature => (new("Oil temperature", "Suhu oli"), "°C", 60, 125),
        LiveValue.FuelRate => (new("Fuel rate", "Laju bahan bakar"), "L/h", 0, 60),
        _ => (new(v.ToString(), v.ToString()), "", double.NegativeInfinity, double.PositiveInfinity),
    };
}

/// <summary>An ECU that answered discovery.</summary>
public sealed record EcuInfo(string Name, uint RequestId, uint ResponseId, string? PartNumber = null, string? SoftwareVersion = null);

/// <summary>
/// Connection to the diagnostic services of a vehicle. The transport and protocol live in the implementation;
/// permission checks live in the diagnostic service that calls it.
/// </summary>
public interface IDiagnosticLink : IAsyncDisposable
{
    /// <summary>True when no physical vehicle is attached.</summary>
    bool IsSimulated { get; }
    string Description { get; }

    ValueTask ConnectAsync(CancellationToken cancellationToken = default);
    ValueTask<IReadOnlyList<EcuInfo>> DiscoverAsync(CancellationToken cancellationToken = default);
    ValueTask<string> ReadVinAsync(CancellationToken cancellationToken = default);
    ValueTask<IReadOnlyList<TroubleCode>> ReadTroubleCodesAsync(CancellationToken cancellationToken = default);
    ValueTask<IReadOnlyList<LiveValue>> SupportedLiveValuesAsync(CancellationToken cancellationToken = default);
    ValueTask<double> ReadLiveValueAsync(LiveValue value, CancellationToken cancellationToken = default);

    /// <summary>Clears codes. Callers must check the safety policy first.</summary>
    ValueTask ClearTroubleCodesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Faults that the virtual vehicle can reproduce, including their effect on live data.</summary>
public enum VirtualFault { None, CylinderOneMisfire, Overheating, WeakAlternator, VacuumLeak, CatalystAging, WheelSpeedSensor }

/// <summary>Virtual vehicle state behind a simulated link. Thread safe for concurrent readers.</summary>
public sealed class VirtualVehicle(Vin vin)
{
    private readonly Lock _gate = new();
    private readonly List<TroubleCode> _codes = [];
    private readonly Dictionary<LiveValue, double> _live = new()
    {
        [LiveValue.EngineLoad] = 22, [LiveValue.CoolantTemperature] = 90, [LiveValue.IntakePressure] = 34, [LiveValue.EngineRpm] = 760,
        [LiveValue.VehicleSpeed] = 0, [LiveValue.IntakeTemperature] = 38, [LiveValue.MassAirFlow] = 2.8, [LiveValue.ThrottlePosition] = 13,
        [LiveValue.RunTime] = 900, [LiveValue.FuelLevel] = 62, [LiveValue.ModuleVoltage] = 14.2, [LiveValue.AmbientTemperature] = 30,
        [LiveValue.OilTemperature] = 96, [LiveValue.FuelRate] = 0.9,
    };

    public Vin Vin { get; } = vin;
    public IReadOnlyList<EcuInfo> Ecus { get; } =
    [
        new("ECM", 0x7E0, 0x7E8, "GRV-ECM-1510", "2.4.1"), new("TCM", 0x7E1, 0x7E9, "GRV-TCM-0610", "1.9.0"), new("ABS", 0x7E2, 0x7EA, "GRV-ABS-0220", "3.0.2"),
    ];
    public IReadOnlyList<TroubleCode> Codes { get { lock (_gate) return [.. _codes]; } }
    public IReadOnlyList<LiveValue> Supported { get { lock (_gate) return [.. _live.Keys.Order()]; } }

    public double this[LiveValue key]
    {
        get { lock (_gate) return _live[key]; }
        set { lock (_gate) _live[key] = value; }
    }

    public void Set(TroubleCode code) { lock (_gate) { _codes.RemoveAll(c => c.Code == code.Code); _codes.Add(code); } }
    public void ClearCodes() { lock (_gate) _codes.RemoveAll(c => c.State != DtcState.Permanent); }

    public VirtualVehicle Inject(VirtualFault fault)
    {
        switch (fault)
        {
            case VirtualFault.CylinderOneMisfire:
                Set(new(DtcCode.Parse("P0301"), DtcState.Confirmed)); Set(new(DtcCode.Parse("P0300"), DtcState.Pending));
                this[LiveValue.EngineRpm] = 690; this[LiveValue.EngineLoad] = 31; this[LiveValue.FuelRate] = 1.3;
                break;
            case VirtualFault.Overheating:
                Set(new(DtcCode.Parse("P0217"), DtcState.Confirmed)); Set(new(DtcCode.Parse("P0128"), DtcState.Pending));
                this[LiveValue.CoolantTemperature] = 118; this[LiveValue.OilTemperature] = 131;
                break;
            case VirtualFault.WeakAlternator:
                Set(new(DtcCode.Parse("P0562"), DtcState.Confirmed)); this[LiveValue.ModuleVoltage] = 12.1;
                break;
            case VirtualFault.VacuumLeak:
                Set(new(DtcCode.Parse("P0171"), DtcState.Confirmed)); this[LiveValue.IntakePressure] = 47; this[LiveValue.EngineRpm] = 980; this[LiveValue.MassAirFlow] = 1.9;
                break;
            case VirtualFault.CatalystAging:
                Set(new(DtcCode.Parse("P0420"), DtcState.Confirmed));
                break;
            case VirtualFault.WheelSpeedSensor:
                Set(new(DtcCode.Parse("C0035"), DtcState.Confirmed, "ABS"));
                break;
        }
        return this;
    }
}

/// <summary>In-process diagnostic link to a <see cref="VirtualVehicle"/>. Needs no CAN stack.</summary>
public sealed class SimulatedDiagnosticLink(VirtualVehicle vehicle) : IDiagnosticLink
{
    public VirtualVehicle Vehicle { get; } = vehicle;
    public bool IsSimulated => true;
    public string Description => "virtual vehicle";
    public ValueTask ConnectAsync(CancellationToken cancellationToken = default) => default;
    public ValueTask<IReadOnlyList<EcuInfo>> DiscoverAsync(CancellationToken cancellationToken = default) => new(Vehicle.Ecus);
    public ValueTask<string> ReadVinAsync(CancellationToken cancellationToken = default) => new(Vehicle.Vin.Value);
    public ValueTask<IReadOnlyList<TroubleCode>> ReadTroubleCodesAsync(CancellationToken cancellationToken = default) => new(Vehicle.Codes);
    public ValueTask<IReadOnlyList<LiveValue>> SupportedLiveValuesAsync(CancellationToken cancellationToken = default) => new(Vehicle.Supported);
    public ValueTask<double> ReadLiveValueAsync(LiveValue value, CancellationToken cancellationToken = default) => new(Vehicle[value]);
    public ValueTask ClearTroubleCodesAsync(CancellationToken cancellationToken = default) { Vehicle.ClearCodes(); return default; }
    public ValueTask DisposeAsync() => default;
}
