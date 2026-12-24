namespace Automotive.Net.AI.Vision;

/// <summary>8-bit greyscale image, row by row.</summary>
public sealed class GrayImage
{
    public GrayImage(int width, int height, byte[]? pixels = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        if (pixels is not null && pixels.Length != width * height) throw new ArgumentException($"Expected {width * height} pixels, got {pixels.Length}.", nameof(pixels));
        (Width, Height, Pixels) = (width, height, pixels ?? new byte[width * height]);
    }

    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }
    public byte this[int x, int y] { get => Pixels[y * Width + x]; set => Pixels[y * Width + x] = value; }

    /// <summary>Binary PGM, readable by most image tools.</summary>
    public void WritePgm(Stream stream)
    {
        stream.Write(System.Text.Encoding.ASCII.GetBytes($"P5\n{Width} {Height}\n255\n"));
        stream.Write(Pixels);
    }
}

public enum DefectKind { Scratch, Pit, Stain }

/// <param name="Score">Contrast against the local background, in noise standard deviations.</param>
public sealed record Defect(DefectKind Kind, int X, int Y, int Width, int Height, int AreaPixels, double Score);

/// <summary>Finds defects in a surface image. Implement it with an ONNX or MediaPipe model for learned detection.</summary>
public interface IDefectDetector
{
    string Name { get; }
    IReadOnlyList<Defect> Detect(GrayImage image);
}

/// <summary>
/// Defect detector without a trained model: subtracts the smooth background, thresholds by the image's own noise level,
/// groups pixels and classifies each group by shape. Suits painted or machined surfaces under even light.
/// </summary>
/// <param name="threshold">Noise standard deviations a pixel must differ from its surroundings.</param>
/// <param name="minimumArea">Smaller groups are treated as noise.</param>
public sealed class SurfaceInspector(double threshold = 4.5, int minimumArea = 12, int backgroundRadius = 24) : IDefectDetector
{
    public string Name => "Surface inspector";

    public IReadOnlyList<Defect> Detect(GrayImage image)
    {
        int w = image.Width, h = image.Height;
        var flat = Flatten(image);
        var difference = Difference(flat, w, h, null);
        // Noise from the median absolute deviation, so the defects themselves do not raise the threshold.
        var sorted = Array.ConvertAll(difference, Math.Abs);
        Array.Sort(sorted);
        float sigma = MathF.Max(0.6f, 1.4826f * sorted[sorted.Length / 2]), high = (float)threshold * sigma, low = high * 0.55f;
        // A large defect pulls the background average towards itself and leaves a false halo. The second pass leaves it out.
        difference = Difference(flat, w, h, Array.ConvertAll(difference, d => Math.Abs(d) > low));
        var visited = new bool[w * h];
        var stack = new Stack<int>();
        var found = new List<Defect>();
        for (int start = 0; start < visited.Length; start++)
        {
            if (visited[start] || Math.Abs(difference[start]) < high) continue;
            // Hysteresis: a strong pixel starts a group, weaker neighbours complete it.
            int minX = w, minY = h, maxX = 0, maxY = 0, area = 0;
            double sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0, sum = 0;
            visited[start] = true;
            stack.Push(start);
            while (stack.TryPop(out int p))
            {
                int x = p % w, y = p / w;
                area++; sum += Math.Abs(difference[p]);
                sx += x; sy += y; sxx += (double)x * x; syy += (double)y * y; sxy += (double)x * y;
                (minX, maxX, minY, maxY) = (Math.Min(minX, x), Math.Max(maxX, x), Math.Min(minY, y), Math.Max(maxY, y));
                for (int ny = Math.Max(0, y - 1); ny <= Math.Min(h - 1, y + 1); ny++)
                    for (int nx = Math.Max(0, x - 1); nx <= Math.Min(w - 1, x + 1); nx++)
                    {
                        int q = ny * w + nx;
                        if (visited[q] || Math.Abs(difference[q]) < low) continue;
                        visited[q] = true;
                        stack.Push(q);
                    }
            }
            if (area < minimumArea) continue;
            // Ratio of the principal axes of the pixel cloud separates lines from blobs at any angle.
            double cx = sx / area, cy = sy / area, a = sxx / area - cx * cx, c = syy / area - cy * cy, b = sxy / area - cx * cy;
            double root = Math.Sqrt((a - c) * (a - c) / 4 + b * b), major = Math.Sqrt((a + c) / 2 + root + 0.08), minor = Math.Sqrt(Math.Max(0, (a + c) / 2 - root) + 0.08);
            double score = sum / area / sigma;
            var kind = major / minor > 4 ? DefectKind.Scratch : area > 260 && score < 14 ? DefectKind.Stain : DefectKind.Pit;
            found.Add(new(kind, minX, minY, maxX - minX + 1, maxY - minY + 1, area, score));
        }
        return [.. found.OrderByDescending(d => d.Score * Math.Sqrt(d.AreaPixels))];
    }

    private const int FixedPoint = 16;

    /// <summary>
    /// Removes the illumination gradient with a least-squares quadratic surface. Without this, windows cut off at the image
    /// border would see the gradient as a defect.
    /// </summary>
    private static int[] Flatten(GrayImage image)
    {
        int w = image.Width, h = image.Height, step = Math.Max(1, Math.Min(w, h) / 80);
        var normal = new double[6, 7];
        Span<double> f = stackalloc double[6];
        for (int y = 0; y < h; y += step)
            for (int x = 0; x < w; x += step)
            {
                Basis(x, y, w, h, f);
                double v = image.Pixels[y * w + x];
                for (int i = 0; i < 6; i++) { for (int j = 0; j < 6; j++) normal[i, j] += f[i] * f[j]; normal[i, 6] += f[i] * v; }
            }
        var c = new double[6];
        for (int i = 0; i < 6; i++) normal[i, i] += 1e-6; // keeps one-pixel-wide images solvable
        for (int i = 0; i < 6; i++) // Gauss-Jordan; the matrix is positive definite, so no pivoting is needed
            for (int k = 0; k < 6; k++)
            {
                if (k == i) continue;
                double m = normal[k, i] / normal[i, i];
                for (int j = i; j < 7; j++) normal[k, j] -= m * normal[i, j];
            }
        for (int i = 0; i < 6; i++) c[i] = normal[i, 6] / normal[i, i];
        var result = new int[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Basis(x, y, w, h, f);
                double surface = 0;
                for (int i = 0; i < 6; i++) surface += c[i] * f[i];
                result[y * w + x] = (int)Math.Round((image.Pixels[y * w + x] - surface) * FixedPoint);
            }
        return result;

        static void Basis(int x, int y, int w, int h, Span<double> f)
        {
            double u = 2.0 * x / w - 1, v = 2.0 * y / h - 1;
            f[0] = 1; f[1] = u; f[2] = v; f[3] = u * u; f[4] = u * v; f[5] = v * v;
        }
    }

    /// <summary>3x3 mean minus a wide box mean. Masked pixels do not count towards the wide mean.</summary>
    private float[] Difference(int[] pixels, int w, int h, bool[]? masked)
    {
        int stride = w + 1;
        long[] all = new long[stride * (h + 1)], sum = masked is null ? all : new long[all.Length], count = new long[all.Length];
        for (int y = 0; y < h; y++)
        {
            long rowAll = 0, rowSum = 0, rowCount = 0;
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, to = (y + 1) * stride + x + 1, above = to - stride;
                bool use = masked is null || !masked[i];
                rowAll += pixels[i];
                if (use) { rowSum += pixels[i]; rowCount++; }
                all[to] = all[above] + rowAll; sum[to] = sum[above] + rowSum; count[to] = count[above] + rowCount;
            }
        }
        float mean(long[] table, long[]? weights, int x, int y, int r)
        {
            int a = Math.Max(0, y - r) * stride, b = Math.Min(h, y + r + 1) * stride, x0 = Math.Max(0, x - r), x1 = Math.Min(w, x + r + 1);
            long box(long[] t) => t[b + x1] - t[a + x1] - t[b + x0] + t[a + x0];
            long n = weights is null ? (b - a) / stride * (x1 - x0) : box(weights);
            return n == 0 ? float.NaN : box(table) / (float)n;
        }
        var d = new float[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float background = mean(sum, count, x, y, backgroundRadius);
                if (float.IsNaN(background)) background = mean(all, null, x, y, backgroundRadius);
                d[y * w + x] = (mean(all, null, x, y, 1) - background) / FixedPoint;
            }
        return d;
    }
}

/// <summary>Detection quality against known defects.</summary>
public sealed record DetectionScore(int TruePositives, int FalsePositives, int Missed)
{
    public double Precision => TruePositives + FalsePositives == 0 ? 1 : (double)TruePositives / (TruePositives + FalsePositives);
    public double Recall => TruePositives + Missed == 0 ? 1 : (double)TruePositives / (TruePositives + Missed);

    /// <summary>A detection counts when its box overlaps a known defect of any kind.</summary>
    public static DetectionScore Compare(IReadOnlyList<Defect> detected, IReadOnlyList<Defect> actual)
    {
        static bool overlap(Defect a, Defect b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
        return new(actual.Count(a => detected.Any(d => overlap(a, d))), detected.Count(d => !actual.Any(a => overlap(a, d))), actual.Count(a => !detected.Any(d => overlap(a, d))));
    }
}

/// <summary>Painted-panel images with known defects, for tests and demonstrations without a camera.</summary>
public static class SyntheticPanel
{
    /// <param name="noise">Sensor noise standard deviation in grey levels.</param>
    public static (GrayImage Image, IReadOnlyList<Defect> Defects) Create(int width = 480, int height = 320, int defects = 5, double noise = 2.5, int seed = 1)
    {
        var random = new Random(seed);
        var field = new double[width * height];
        for (int y = 0; y < height; y++) // uneven light across the panel
            for (int x = 0; x < width; x++)
                field[y * width + x] = 150 + 35 * Math.Sin(x * 1.7 / width + 0.4) * Math.Cos(y * 1.3 / height - 0.3);
        var truth = new List<Defect>();
        for (int i = 0; i < defects; i++)
        {
            var kind = (DefectKind)(i % 3);
            double cx = random.Next(50, width - 50), cy = random.Next(40, height - 40), angle = random.NextDouble() * Math.PI, depth = kind == DefectKind.Stain ? -22 : random.Next(2) == 0 ? -55 : 60;
            double length = kind == DefectKind.Scratch ? 18 + random.NextDouble() * 22 : 0, radius = kind switch { DefectKind.Scratch => 1.3, DefectKind.Pit => 2.6 + random.NextDouble() * 2, _ => 10 + random.NextDouble() * 5 };
            var (sin, cos) = Math.SinCos(angle);
            int reachX = (int)(Math.Abs(cos) * length + radius + 2), reachY = (int)(Math.Abs(sin) * length + radius + 2), area = 0;
            for (int y = Math.Max(0, (int)cy - reachY); y <= Math.Min(height - 1, (int)cy + reachY); y++)
                for (int x = Math.Max(0, (int)cx - reachX); x <= Math.Min(width - 1, (int)cx + reachX); x++)
                {
                    double along = Math.Clamp((x - cx) * cos + (y - cy) * sin, -length, length), dx = x - cx - along * cos, dy = y - cy - along * sin;
                    double cover = Math.Clamp(radius + 0.5 - Math.Sqrt(dx * dx + dy * dy), 0, 1);
                    if (cover <= 0) continue;
                    field[y * width + x] += depth * cover;
                    area++;
                }
            truth.Add(new(kind, (int)cx - reachX + 1, (int)cy - reachY + 1, 2 * reachX - 1, 2 * reachY - 1, area, Math.Abs(depth) / Math.Max(noise, 0.1)));
        }
        var image = new GrayImage(width, height);
        for (int i = 0; i < field.Length; i++)
            image.Pixels[i] = (byte)Math.Clamp(field[i] + noise * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()), 0, 255);
        return (image, truth);
    }
}
