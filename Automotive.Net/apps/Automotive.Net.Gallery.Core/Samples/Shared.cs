using System.Globalization;
using Automotive.Net.Core;

namespace Automotive.Net.Gallery.Samples;

internal static class Shared
{
    public static LocalizedText L(string en, string id) => new(en, id);
    public static string F(this double v, string format = "0.##") => v.ToString(format, CultureInfo.InvariantCulture);
    public static string Rp(this Money m) => (m.Currency == "IDR" ? "Rp " : m.Currency + " ") + m.Amount.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
    public static double Millions(this Money m) => (double)m.Amount / 1e6;
    public static double[] Range(double from, double to, int count) => [.. Enumerable.Range(0, count).Select(i => from + (to - from) * i / (count - 1))];
    public static Func<SampleInput, CancellationToken, Task<SampleOutput>> Sync(Func<SampleInput, SampleOutput> run) => (input, token) => Task.Run(() => run(input), token);

    /// <summary>Metric names are identifiers in the library, so the gallery translates them.</summary>
    public static string Name(this SampleInput input, string metric) => input.Language != "id" ? metric : metric switch
    {
        "Top speed" => "Kecepatan tertinggi", "Distance" => "Jarak", "0-100 km/h" => "0-100 km/jam", "Braking distance 100-0" => "Jarak pengereman 100-0",
        "Fuel consumption" => "Konsumsi bahan bakar", "Energy consumption" => "Konsumsi energi", "Final SOC" => "SOC akhir",
        "Peak lateral acceleration" => "Percepatan lateral puncak", "Largest path error" => "Penyimpangan lintasan terbesar",
        "Average speed" => "Kecepatan rata-rata", "Peak acceleration" => "Percepatan puncak", "Peak deceleration" => "Perlambatan puncak", _ => metric,
    };
}
