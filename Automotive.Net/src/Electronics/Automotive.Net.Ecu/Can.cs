using System.Buffers.Binary;
using System.Globalization;
using System.Text.RegularExpressions;
using Automotive.Net.Native;
using Automotive.Net.Signals;

namespace Automotive.Net.Ecu;

/// <summary>A signal inside a CAN message, using DBC conventions.</summary>
public sealed record CanSignal(string Name, int StartBit, int Length, bool BigEndian, bool Signed, double Factor, double Offset, double Min, double Max, string Unit)
{
    /// <summary>Raw value to text, for example gear positions.</summary>
    public IReadOnlyDictionary<long, string> ValueTable { get; init; } = new Dictionary<long, string>();
}

/// <summary>A CAN message with its signals.</summary>
public sealed record CanMessage(uint Id, bool Extended, string Name, int Length, string Sender, IReadOnlyList<CanSignal> Signals)
{
    public CanSignal Signal(string name) => Signals.FirstOrDefault(s => s.Name == name) ?? throw new KeyNotFoundException($"Message {Name} has no signal '{name}'.");

    /// <summary>Decodes every signal of one frame.</summary>
    public IReadOnlyDictionary<string, double> Decode(ReadOnlySpan<byte> data)
    {
        Span<byte> padded = stackalloc byte[8];
        Load(data, padded);
        var result = new Dictionary<string, double>(Signals.Count);
        Span<double> value = stackalloc double[1];
        foreach (var s in Signals)
        {
            NativeKernels.DecodeCan(padded, value, s.StartBit, s.Length, s.BigEndian, s.Signed, s.Factor, s.Offset);
            result[s.Name] = value[0];
        }
        return result;
    }

    /// <summary>Encodes signals into a frame. Missing signals are zero; values outside the raw range are clamped.</summary>
    public byte[] Encode(IReadOnlyDictionary<string, double> values)
    {
        if (Length > 8) throw new NotSupportedException("Only classic CAN payloads of up to 8 bytes are supported.");
        ulong little = 0, big = 0;
        foreach (var (name, value) in values)
        {
            var s = Signal(name);
            double raw = Math.Round((value - s.Offset) / s.Factor);
            double min = s.Signed ? -Math.Pow(2, s.Length - 1) : 0, max = Math.Pow(2, s.Signed ? s.Length - 1 : s.Length) - 1;
            raw = Math.Clamp(raw, min, max);
            ulong mask = s.Length == 64 ? ulong.MaxValue : (1UL << s.Length) - 1;
            ulong bits = (raw < 0 ? (ulong)(long)raw : (ulong)raw) & mask;
            if (s.BigEndian) big |= bits << ((7 - s.StartBit / 8) * 8 + s.StartBit % 8 + 1 - s.Length);
            else little |= bits << s.StartBit;
        }
        Span<byte> buffer = stackalloc byte[8], other = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64LittleEndian(buffer, little);
        BinaryPrimitives.WriteUInt64BigEndian(other, big);
        for (int i = 0; i < 8; i++) buffer[i] |= other[i];
        return buffer[..Length].ToArray();
    }

    /// <summary>Decodes one signal from a recording into a time series.</summary>
    public TimeSeries DecodeSeries(string signal, IReadOnlyList<(double Time, byte[] Data)> frames)
    {
        var s = Signal(signal);
        var payloads = new byte[frames.Count * 8];
        var times = new double[frames.Count];
        for (int i = 0; i < frames.Count; i++)
        {
            Load(frames[i].Data, payloads.AsSpan(i * 8, 8));
            times[i] = frames[i].Time;
        }
        var values = new double[frames.Count];
        NativeKernels.DecodeCan(payloads, values, s.StartBit, s.Length, s.BigEndian, s.Signed, s.Factor, s.Offset);
        return new(new(s.Name, s.Unit, s.Min, s.Max), times, values);
    }

    private void Load(ReadOnlySpan<byte> data, Span<byte> target)
    {
        if (data.Length < Length || data.Length > 8) throw new ArgumentException($"{Name} expects {Length} bytes, got {data.Length}.");
        target.Clear();
        data.CopyTo(target);
    }
}

/// <summary>A CAN database. Reads the common subset of the DBC format.</summary>
public sealed partial class CanDatabase
{
    private readonly Dictionary<uint, CanMessage> _byId;

    public CanDatabase(IEnumerable<CanMessage> messages)
    {
        Messages = [.. messages];
        _byId = Messages.ToDictionary(m => m.Id);
    }

    public IReadOnlyList<CanMessage> Messages { get; }
    public bool TryGet(uint id, out CanMessage? message) => _byId.TryGetValue(id, out message);
    public CanMessage Message(string name) => Messages.FirstOrDefault(m => m.Name == name) ?? throw new KeyNotFoundException($"Unknown CAN message '{name}'.");

    /// <summary>Parses BO_, SG_ and VAL_ records. Other DBC sections are ignored; multiplexed signals are rejected.</summary>
    public static CanDatabase ParseDbc(string text)
    {
        var messages = new List<(uint Id, bool Ext, string Name, int Length, string Sender, List<CanSignal> Signals)>();
        int number = 0;
        foreach (var raw in text.Split('\n'))
        {
            number++;
            var line = raw.Trim();
            if (line.StartsWith("BO_ ", StringComparison.Ordinal))
            {
                var m = MessagePattern().Match(line);
                if (!m.Success) throw Error("message");
                uint id = uint.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                messages.Add((id & 0x1FFFFFFF, (id & 0x80000000) != 0, m.Groups[2].Value, int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture), m.Groups[4].Value, []));
            }
            else if (line.StartsWith("SG_ ", StringComparison.Ordinal))
            {
                var m = SignalPattern().Match(line);
                if (!m.Success || messages.Count == 0) throw Error("signal");
                if (m.Groups["mux"].Length > 0) throw new NotSupportedException($"DBC line {number}: multiplexed signals are not supported.");
                int I(string g) => int.Parse(m.Groups[g].Value, CultureInfo.InvariantCulture);
                double D(string g) => double.Parse(m.Groups[g].Value, CultureInfo.InvariantCulture);
                messages[^1].Signals.Add(new(m.Groups["name"].Value, I("start"), I("len"), m.Groups["order"].Value == "0", m.Groups["sign"].Value == "-", D("f"), D("o"), D("min"), D("max"), m.Groups["unit"].Value));
            }
            else if (line.StartsWith("VAL_ ", StringComparison.Ordinal) && ValuesPattern().Match(line) is { Success: true } v)
            {
                uint id = uint.Parse(v.Groups[1].Value, CultureInfo.InvariantCulture) & 0x1FFFFFFF;
                var signals = messages.FirstOrDefault(x => x.Id == id).Signals;
                int index = signals?.FindIndex(s => s.Name == v.Groups[2].Value) ?? -1;
                if (index >= 0)
                    signals![index] = signals[index] with { ValueTable = ValuePattern().Matches(v.Groups[3].Value).ToDictionary(x => long.Parse(x.Groups[1].Value, CultureInfo.InvariantCulture), x => x.Groups[2].Value) };
            }
        }
        return new(messages.Select(m => new CanMessage(m.Id, m.Ext, m.Name, m.Length, m.Sender, m.Signals)));

        FormatException Error(string what) => new($"DBC line {number}: invalid {what} definition.");
    }

    [GeneratedRegex(@"^BO_\s+(\d+)\s+(\w+)\s*:\s*(\d+)\s+(\w+)")] private static partial Regex MessagePattern();
    [GeneratedRegex(@"^SG_\s+(?<name>\w+)\s+(?<mux>[Mm]\d*[Mm]?)?\s*:\s*(?<start>\d+)\|(?<len>\d+)@(?<order>[01])(?<sign>[+-])\s*\((?<f>[^,]+),(?<o>[^)]+)\)\s*\[(?<min>[^|]+)\|(?<max>[^\]]+)\]\s*""(?<unit>[^""]*)""")] private static partial Regex SignalPattern();
    [GeneratedRegex(@"^VAL_\s+(\d+)\s+(\w+)\s+(.*);")] private static partial Regex ValuesPattern();
    [GeneratedRegex(@"(-?\d+)\s+""([^""]*)""")] private static partial Regex ValuePattern();
}

/// <summary>CAN database of the virtual vehicle.</summary>
public static class GraviCan
{
    public const string Dbc = """
        VERSION "1.0"
        BU_: ECM TCM BCM BMS
        BO_ 256 EngineStatus: 8 ECM
         SG_ EngineSpeed : 7|16@0+ (0.25,0) [0|16383.75] "rpm" TCM
         SG_ EngineTorque : 23|16@0- (0.1,0) [-3276.8|3276.7] "Nm" TCM
         SG_ CoolantTemp : 32|8@1+ (1,-40) [-40|215] "degC" BCM
         SG_ Throttle : 40|8@1+ (0.4,0) [0|102] "%" TCM
        BO_ 512 VehicleMotion: 8 BCM
         SG_ VehicleSpeed : 0|16@1+ (0.01,0) [0|655.35] "km/h" ECM
         SG_ LongAccel : 16|12@1- (0.01,0) [-20.48|20.47] "m/s2" ECM
         SG_ LatAccel : 28|12@1- (0.01,0) [-20.48|20.47] "m/s2" ECM
         SG_ SteeringAngle : 40|16@1- (0.1,0) [-3276.8|3276.7] "deg" ECM
        BO_ 528 GearStatus: 2 TCM
         SG_ Gear : 0|4@1+ (1,0) [0|15] "" ECM
         SG_ OilTemp : 8|8@1+ (1,-40) [-40|215] "degC" ECM
        BO_ 768 BatteryStatus: 8 BMS
         SG_ PackVoltage : 0|16@1+ (0.1,0) [0|6553.5] "V" ECM
         SG_ PackCurrent : 16|16@1- (0.1,0) [-3276.8|3276.7] "A" ECM
         SG_ StateOfCharge : 32|10@1+ (0.1,0) [0|102.3] "%" ECM
         SG_ PackTemp : 48|8@1+ (1,-40) [-40|215] "degC" ECM
        VAL_ 528 Gear 0 "Neutral" 1 "First" 2 "Second" 3 "Third" 4 "Fourth" 5 "Fifth" 6 "Sixth" 15 "Reverse" ;
        """;

    public static CanDatabase Database { get; } = CanDatabase.ParseDbc(Dbc);
}
