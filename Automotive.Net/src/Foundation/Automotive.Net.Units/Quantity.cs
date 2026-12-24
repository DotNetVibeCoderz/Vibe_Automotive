using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Automotive.Net.Units;

/// <summary>Contract shared by every physical quantity. Values are always stored in SI base units.</summary>
public interface IQuantity<TSelf> : IComparable<TSelf> where TSelf : struct, IQuantity<TSelf>
{
    /// <summary>Unit symbols and their factor to SI. The first entry is the SI unit.</summary>
    static abstract ReadOnlySpan<(string Symbol, double Factor)> UnitTable { get; }

    static abstract TSelf FromSi(double value);

    double SiValue { get; }
}

/// <summary>Text conversion for quantities.</summary>
public static class QuantityText
{
    public static T Parse<T>(string text) where T : struct, IQuantity<T> =>
        TryParse<T>(text, out var value) ? value : throw new FormatException($"'{text}' is not a valid {typeof(T).Name}.");

    public static bool TryParse<T>(string? text, out T value) where T : struct, IQuantity<T>
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var span = text.AsSpan().Trim();

        // The number ends at the last character that still parses; symbols such as "m2" contain digits.
        int split = 0;
        while (split < span.Length && (char.IsAsciiDigit(span[split]) || span[split] is '.' or '-' or '+'
               || (span[split] is 'e' or 'E' && split + 1 < span.Length && (char.IsAsciiDigit(span[split + 1]) || span[split + 1] is '-' or '+')))) split++;
        if (!double.TryParse(span[..split], NumberStyles.Float, CultureInfo.InvariantCulture, out var number)) return false;

        var symbol = span[split..].Trim();
        if (symbol.IsEmpty)
        {
            value = T.FromSi(number);
            return true;
        }
        foreach (var (candidate, factor) in T.UnitTable)
        {
            if (!symbol.SequenceEqual(candidate)) continue;
            value = T.FromSi(number * factor);
            return true;
        }
        return false;
    }

    public static string Format<T>(T quantity, string symbol) where T : struct, IQuantity<T>
    {
        foreach (var (candidate, factor) in T.UnitTable)
            if (candidate == symbol)
                return (quantity.SiValue / factor).ToString("0.###", CultureInfo.InvariantCulture) + " " + symbol;
        throw new FormatException($"'{symbol}' is not a unit of {typeof(T).Name}.");
    }
}

/// <summary>Writes quantities as text with a unit (<c>"1450 kg"</c>) and also reads plain SI numbers.</summary>
public sealed class QuantityJsonConverter<T> : JsonConverter<T> where T : struct, IQuantity<T>
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number ? T.FromSi(reader.GetDouble()) : QuantityText.Parse<T>(reader.GetString()!);

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(value.SiValue.ToString("R", CultureInfo.InvariantCulture) + " " + SiSymbol);

    private static readonly string SiSymbol = FindSi();

    private static string FindSi()
    {
        foreach (var (symbol, factor) in T.UnitTable) if (factor == 1) return symbol;
        throw new InvalidOperationException($"{typeof(T).Name} has no SI unit.");
    }
}

/// <summary>An absolute temperature. It is separate from the generated quantities because Celsius has an offset.</summary>
[JsonConverter(typeof(TemperatureJsonConverter))]
public readonly record struct Temperature(double Kelvins) : IComparable<Temperature>
{
    public double Celsius => Kelvins - 273.15;
    public double Fahrenheit => Celsius * 1.8 + 32;
    public static Temperature FromKelvins(double value) => new(value);
    public static Temperature FromCelsius(double value) => new(value + 273.15);
    public static Temperature FromFahrenheit(double value) => FromCelsius((value - 32) / 1.8);
    public int CompareTo(Temperature other) => Kelvins.CompareTo(other.Kelvins);
    public static bool operator <(Temperature a, Temperature b) => a.Kelvins < b.Kelvins;
    public static bool operator >(Temperature a, Temperature b) => a.Kelvins > b.Kelvins;
    public override string ToString() => Kelvins.ToString("G15", CultureInfo.InvariantCulture) + " K";
}

internal sealed class TemperatureJsonConverter : JsonConverter<Temperature>
{
    public override Temperature Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number) return new(reader.GetDouble());
        var text = reader.GetString()!.Trim();
        var number = double.Parse(text.TrimEnd('K', 'C', ' '), CultureInfo.InvariantCulture);
        return text.EndsWith('C') ? Temperature.FromCelsius(number) : new(number);
    }

    public override void Write(Utf8JsonWriter writer, Temperature value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
}

/// <summary>Dimensional relations between quantities.</summary>
public static class Physics
{
    /// <summary>Standard gravity, m/s².</summary>
    public const double Gravity = 9.80665;

    public static Power Times(this Torque torque, AngularSpeed speed) => new(torque.NewtonMeters * speed.RadiansPerSecond);
    public static Power Times(this Force force, Speed speed) => new(force.Newtons * speed.MetersPerSecond);
    public static Power Times(this Voltage voltage, Current current) => new(voltage.Volts * current.Amperes);
    public static Torque AtRadius(this Force force, Length radius) => new(force.Newtons * radius.Meters);
    public static Force Times(this Mass mass, Acceleration acceleration) => new(mass.Kilograms * acceleration.MetersPerSecondSquared);
    public static Energy Over(this Power power, TimeSpan duration) => new(power.Watts * duration.TotalSeconds);
    public static Length Over(this Speed speed, TimeSpan duration) => new(speed.MetersPerSecond * duration.TotalSeconds);
    public static Force Weight(this Mass mass) => new(mass.Kilograms * Gravity);
    public static Energy KineticEnergy(this Mass mass, Speed speed) => new(0.5 * mass.Kilograms * speed.MetersPerSecond * speed.MetersPerSecond);
}
