namespace Automotive.Net.Manufacturing.Quality;

/// <summary>A rule violation on a control chart.</summary>
public sealed record SpcSignal(int Subgroup, string Rule);

/// <summary>X̄–R control chart.</summary>
public sealed record ControlChart(double[] Means, double[] Ranges, double CenterLine, double Upper, double Lower, double MeanRange, double RangeUpper, double RangeLower, double Sigma, IReadOnlyList<SpcSignal> Signals)
{
    public bool InControl => Signals.Count == 0;
}

/// <summary>Process capability against specification limits.</summary>
/// <param name="Cp">Potential capability (within-subgroup sigma).</param>
/// <param name="Cpk">Capability with centring.</param>
/// <param name="Ppk">Long-term performance (overall sigma).</param>
/// <param name="DefectsPerMillion">Expected defects for a normal distribution.</param>
public sealed record Capability(double Cp, double Cpk, double Pp, double Ppk, double DefectsPerMillion);

/// <summary>Statistical process control (AIAG SPC constants).</summary>
public static class Spc
{
    // A2, D3, D4 and d2 for subgroup sizes 2..10.
    private static readonly (double A2, double D3, double D4, double D2)[] Constants =
        [(1.880, 0, 3.267, 1.128), (1.023, 0, 2.574, 1.693), (0.729, 0, 2.282, 2.059), (0.577, 0, 2.114, 2.326), (0.483, 0, 2.004, 2.534),
         (0.419, 0.076, 1.924, 2.704), (0.373, 0.136, 1.864, 2.847), (0.337, 0.184, 1.816, 2.970), (0.308, 0.223, 1.777, 3.078)];

    public static ControlChart XbarR(IReadOnlyList<double[]> subgroups)
    {
        if (subgroups.Count < 2) throw new ArgumentException("At least two subgroups are required.", nameof(subgroups));
        int n = subgroups[0].Length;
        if (n is < 2 or > 10 || subgroups.Any(s => s.Length != n)) throw new ArgumentException("Subgroups must all have the same size, from 2 to 10.", nameof(subgroups));
        var c = Constants[n - 2];
        double[] means = [.. subgroups.Select(s => s.Average())], ranges = [.. subgroups.Select(s => s.Max() - s.Min())];
        double center = means.Average(), rbar = ranges.Average(), sigma = rbar / c.D2;
        var signals = Rules(means, center, c.A2 * rbar / 3).Concat(ranges.Select((r, i) => (r, i)).Where(x => x.r > c.D4 * rbar || x.r < c.D3 * rbar).Select(x => new SpcSignal(x.i, "Range outside limits")));
        return new(means, ranges, center, center + c.A2 * rbar, center - c.A2 * rbar, rbar, c.D4 * rbar, c.D3 * rbar, sigma, [.. signals.OrderBy(s => s.Subgroup)]);
    }

    /// <summary>Western Electric rules 1–4.</summary>
    /// <param name="sigma">Standard deviation of the plotted points.</param>
    public static IReadOnlyList<SpcSignal> Rules(IReadOnlyList<double> points, double center, double sigma)
    {
        var signals = new List<SpcSignal>();
        for (int i = 0; i < points.Count; i++)
        {
            double Z(int k) => (points[k] - center) / sigma;
            if (Math.Abs(Z(i)) > 3) signals.Add(new(i, "Point beyond 3 sigma"));
            foreach (int side in (ReadOnlySpan<int>)[1, -1])
            {
                if (Z(i) * side > 2 && Beyond(i, 3, 2, side) >= 2) signals.Add(new(i, "2 of 3 points beyond 2 sigma"));
                if (Z(i) * side > 1 && Beyond(i, 5, 1, side) >= 4) signals.Add(new(i, "4 of 5 points beyond 1 sigma"));
                if (i >= 7 && Beyond(i, 8, 0, side) == 8) signals.Add(new(i, "8 points on one side"));
            }
            int Beyond(int end, int window, double limit, int side)
            {
                int count = 0;
                for (int k = Math.Max(0, end - window + 1); k <= end; k++) if (Z(k) * side > limit) count++;
                return count;
            }
        }
        return signals;
    }

    public static Capability Capability(IReadOnlyList<double[]> subgroups, double lowerLimit, double upperLimit)
    {
        if (upperLimit <= lowerLimit) throw new ArgumentException("The upper limit must be above the lower limit.");
        double within = XbarR(subgroups).Sigma;
        var all = subgroups.SelectMany(s => s).ToArray();
        double mean = all.Average(), overall = Math.Sqrt(all.Sum(x => (x - mean) * (x - mean)) / (all.Length - 1));
        double Index(double sigma) => Math.Min(upperLimit - mean, mean - lowerLimit) / (3 * sigma);
        double ppm = (NormalTail((upperLimit - mean) / overall) + NormalTail((mean - lowerLimit) / overall)) * 1e6;
        return new((upperLimit - lowerLimit) / (6 * within), Index(within), (upperLimit - lowerLimit) / (6 * overall), Index(overall), ppm);
    }

    /// <summary>Upper tail of the standard normal distribution (Abramowitz and Stegun 7.1.26).</summary>
    internal static double NormalTail(double z)
    {
        if (z < 0) return 1 - NormalTail(-z);
        double x = z / Math.Sqrt(2), t = 1 / (1 + 0.3275911 * x);
        return 0.5 * t * (0.254829592 + t * (-0.284496736 + t * (1.421413741 + t * (-1.453152027 + t * 1.061405429)))) * Math.Exp(-x * x);
    }
}

/// <summary>A measured feature with tolerance.</summary>
public sealed record Characteristic(string Id, string Name, double Nominal, double LowerTolerance, double UpperTolerance, string Unit, bool IsCritical = false)
{
    public double Lower => Nominal + LowerTolerance;
    public double Upper => Nominal + UpperTolerance;
}

public sealed record InspectionResult(Characteristic Characteristic, double Measured)
{
    public bool Passed => Measured >= Characteristic.Lower && Measured <= Characteristic.Upper;
    /// <summary>Deviation as a share of the tolerance on that side; above 1 is out of tolerance.</summary>
    public double ToleranceUse => Measured >= Characteristic.Nominal
        ? (Measured - Characteristic.Nominal) / Characteristic.UpperTolerance : (Measured - Characteristic.Nominal) / Characteristic.LowerTolerance;
}

public enum Disposition { Accept, Rework, Reject }

/// <summary>Dimensional inspection plan for a product.</summary>
public sealed record InspectionPlan(string ProductId, IReadOnlyList<Characteristic> Characteristics)
{
    public (Disposition Disposition, IReadOnlyList<InspectionResult> Results) Evaluate(IReadOnlyDictionary<string, double> measurements)
    {
        var results = Characteristics.Select(c => new InspectionResult(c, measurements.TryGetValue(c.Id, out var m) ? m
            : throw new KeyNotFoundException($"Characteristic '{c.Id}' was not measured."))).ToArray();
        var disposition = results.Any(r => !r.Passed && r.Characteristic.IsCritical) ? Disposition.Reject : results.Any(r => !r.Passed) ? Disposition.Rework : Disposition.Accept;
        return (disposition, results);
    }
}

/// <summary>Pareto ranking of defect causes with cumulative share.</summary>
public static class Pareto
{
    public static IReadOnlyList<(string Category, int Count, double CumulativeShare)> Rank(IEnumerable<string> defects)
    {
        var groups = defects.GroupBy(d => d).Select(g => (g.Key, Count: g.Count())).OrderByDescending(g => g.Count).ThenBy(g => g.Key, StringComparer.Ordinal).ToArray();
        double total = groups.Sum(g => g.Count), running = 0;
        return [.. groups.Select(g => (g.Key, g.Count, (running += g.Count) / total))];
    }
}
