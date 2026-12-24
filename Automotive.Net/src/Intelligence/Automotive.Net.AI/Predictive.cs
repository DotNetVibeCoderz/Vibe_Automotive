using Automotive.Net.Signals;

namespace Automotive.Net.AI;

/// <summary>Observed life of one component.</summary>
/// <param name="Failed">False when the component was still working at the last observation (censored).</param>
public readonly record struct LifeObservation(double Usage, bool Failed);

/// <summary>Weibull life model fitted by maximum likelihood, including components that have not failed yet.</summary>
/// <param name="Shape">Below 1: early failures. About 1: random. Above 1: wear-out.</param>
/// <param name="Scale">Usage at which 63.2% have failed.</param>
public sealed record WeibullModel(double Shape, double Scale)
{
    public double Reliability(double usage) => usage <= 0 ? 1 : Math.Exp(-Math.Pow(usage / Scale, Shape));

    /// <summary>Usage by which the given share has failed. <c>LifeAt(0.1)</c> is the B10 life.</summary>
    public double LifeAt(double failedShare) => Scale * Math.Pow(-Math.Log(1 - failedShare), 1 / Shape);

    /// <summary>Probability of failing within the next <paramref name="horizon"/>, given survival up to now.</summary>
    public double FailureProbability(double usage, double horizon) => 1 - Reliability(usage + horizon) / Reliability(usage);

    /// <summary>Median remaining usage, given survival up to now.</summary>
    public double RemainingLife(double usage) => Scale * Math.Pow(Math.Pow(usage / Scale, Shape) + Math.Log(2), 1 / Shape) - usage;

    /// <summary>Replacement interval with the lowest cost per unit of usage. Infinite when wear-out is too weak to plan for.</summary>
    public double OptimalReplacement(double plannedCost, double failureCost)
    {
        if (Shape <= 1 || failureCost <= plannedCost) return double.PositiveInfinity;
        double best = double.PositiveInfinity, bestCost = failureCost / MeanLife(LifeAt(0.9999)), integral = 0, step = Scale / 500;
        for (int i = 1; i <= 1500; i++)
        {
            double t = i * step;
            integral += (Reliability(t - step) + Reliability(t)) / 2 * step;
            double r = Reliability(t), cost = (plannedCost * r + failureCost * (1 - r)) / integral;
            if (cost < bestCost) (best, bestCost) = (t, cost);
        }
        return best;
    }

    private double MeanLife(double until)
    {
        double sum = 0, step = until / 2000;
        for (int i = 0; i < 2000; i++) sum += Reliability((i + 0.5) * step) * step;
        return sum;
    }

    /// <exception cref="ArgumentException">Fewer than two failures.</exception>
    public static WeibullModel Fit(IReadOnlyCollection<LifeObservation> data)
    {
        int failures = data.Count(d => d.Failed);
        if (failures < 2) throw new ArgumentException("At least two observed failures are needed.", nameof(data));
        if (data.Any(d => d.Usage <= 0)) throw new ArgumentException("Usage must be positive.", nameof(data));
        double max = data.Max(d => d.Usage), meanLog = data.Where(d => d.Failed).Average(d => Math.Log(d.Usage / max));
        // The profile likelihood equation for the shape rises monotonically, so bisection always converges.
        double score(double k)
        {
            double sum = 0, weighted = 0;
            foreach (var d in data) { double x = d.Usage / max, p = Math.Pow(x, k); sum += p; weighted += p * Math.Log(x); }
            return weighted / sum - 1 / k - meanLog;
        }
        double low = 0.05, high = 50;
        for (int i = 0; i < 80; i++) { double mid = (low + high) / 2; if (score(mid) < 0) low = mid; else high = mid; }
        double shape = (low + high) / 2;
        return new(shape, max * Math.Pow(data.Sum(d => Math.Pow(d.Usage / max, shape)) / failures, 1 / shape));
    }
}

/// <summary>Logistic regression with standardised inputs: turns condition features into a failure risk.</summary>
public sealed class FailureClassifier
{
    private readonly double[] _mean, _scale, _weights;
    private readonly double _bias;

    private FailureClassifier(IReadOnlyList<string> features, double[] mean, double[] scale, double[] weights, double bias) =>
        (Features, _mean, _scale, _weights, _bias) = (features, mean, scale, weights, bias);

    public IReadOnlyList<string> Features { get; }

    /// <summary>Influence per standard deviation. The sign gives the direction.</summary>
    public IReadOnlyList<(string Feature, double Weight)> Influence => [.. Features.Zip(_weights).OrderByDescending(x => Math.Abs(x.Second))];

    public double Predict(ReadOnlySpan<double> x)
    {
        if (x.Length != _weights.Length) throw new ArgumentException($"Expected {_weights.Length} features, got {x.Length}.", nameof(x));
        double z = _bias;
        for (int i = 0; i < _weights.Length; i++) z += _weights[i] * (x[i] - _mean[i]) / _scale[i];
        return 1 / (1 + Math.Exp(-z));
    }

    public static FailureClassifier Train(IReadOnlyList<string> features, IReadOnlyList<(double[] X, bool Failed)> rows, double regularization = 0.01, int iterations = 600)
    {
        int n = features.Count;
        if (rows.Count == 0 || rows.Any(r => r.X.Length != n)) throw new ArgumentException("Every row needs one value per feature.", nameof(rows));
        var mean = new double[n]; var scale = new double[n]; var w = new double[n]; var g = new double[n];
        for (int j = 0; j < n; j++)
        {
            mean[j] = rows.Average(r => r.X[j]);
            double sd = Math.Sqrt(rows.Average(r => (r.X[j] - mean[j]) * (r.X[j] - mean[j])));
            scale[j] = sd > 1e-12 ? sd : 1;
        }
        double bias = 0;
        for (int it = 0; it < iterations; it++)
        {
            Array.Clear(g);
            double gb = 0;
            foreach (var (x, failed) in rows)
            {
                double z = bias;
                for (int j = 0; j < n; j++) z += w[j] * (x[j] - mean[j]) / scale[j];
                double e = 1 / (1 + Math.Exp(-z)) - (failed ? 1 : 0);
                gb += e;
                for (int j = 0; j < n; j++) g[j] += e * (x[j] - mean[j]) / scale[j];
            }
            double rate = 1.0 / rows.Count;
            bias -= rate * gb;
            for (int j = 0; j < n; j++) w[j] -= rate * g[j] + regularization * w[j] * 0.1;
        }
        return new(features, mean, scale, w, bias);
    }
}

/// <summary>A stretch of a signal that does not fit its recent behaviour.</summary>
public sealed record Anomaly(double Start, double End, double PeakScore, double PeakValue);

/// <summary>Finds outliers with a rolling median and median absolute deviation, which outliers themselves barely affect.</summary>
public static class AnomalyDetector
{
    /// <param name="window">Number of previous samples that define normal behaviour.</param>
    /// <param name="threshold">Robust standard deviations. 5 to 6 keeps false alarms rare on noisy signals.</param>
    public static IReadOnlyList<Anomaly> Detect(TimeSeries series, int window = 60, double threshold = 6)
    {
        if (window < 5) throw new ArgumentOutOfRangeException(nameof(window), "Use at least 5 samples.");
        var t = series.Times; var v = series.Values;
        var found = new List<Anomaly>();
        var recent = new Queue<double>(); var sorted = new double[window]; var deviation = new double[window];
        double floor = Math.Max(1e-9, series.Count > 1 ? series.Statistics().StandardDeviation * 0.01 : 0);
        Anomaly? open = null;
        int rejected = 0;
        for (int i = 0; i < v.Length; i++)
        {
            double score = 0;
            if (recent.Count == window)
            {
                recent.CopyTo(sorted, 0);
                Array.Sort(sorted);
                double median = (sorted[(window - 1) / 2] + sorted[window / 2]) / 2;
                for (int k = 0; k < window; k++) deviation[k] = Math.Abs(sorted[k] - median);
                Array.Sort(deviation);
                double sigma = Math.Max(floor, 1.4826 * (deviation[(window - 1) / 2] + deviation[window / 2]) / 2);
                score = Math.Abs(v[i] - median) / sigma;
            }
            bool outlier = score > threshold;
            if (outlier)
                open = open is null ? new(t[i], t[i], score, v[i]) : score > open.PeakScore ? open with { End = t[i], PeakScore = score, PeakValue = v[i] } : open with { End = t[i] };
            else if (open is not null) { found.Add(open); open = null; }
            // Outliers do not enter the reference window, unless they last so long that they are the new normal.
            rejected = outlier ? rejected + 1 : 0;
            if (!outlier || rejected > window) { if (recent.Count == window) recent.Dequeue(); recent.Enqueue(v[i]); }
        }
        if (open is not null) found.Add(open);
        return found;
    }
}
