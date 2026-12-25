using System.Globalization;
using System.Net;
using System.Text;
using Automotive.Net.Signals;

namespace Automotive.Net.Visualization;

public enum SeriesKind { Line, Scatter, Bar, Band }

/// <summary>One data series.</summary>
/// <param name="Upper">Upper edge of a <see cref="SeriesKind.Band"/>; <paramref name="Y"/> is the lower edge.</param>
/// <param name="Slot">Palette slot. Keep it fixed per entity so filtering does not repaint the others.</param>
public sealed record ChartSeries(string Name, IReadOnlyList<double> X, IReadOnlyList<double> Y, SeriesKind Kind = SeriesKind.Line, int Slot = 0, IReadOnlyList<double>? Upper = null)
{
    public static ChartSeries From(TimeSeries s, string name, int slot = 0, double scale = 1, int maxPoints = 600)
    {
        var step = Math.Max(1, (s.Count + maxPoints - 1) / maxPoints);
        var x = new List<double>(); var y = new List<double>();
        for (int i = 0; i < s.Count; i += step) { x.Add(s.Times[i]); y.Add(s.Values[i] * scale); }
        if (s.Count > 0 && (s.Count - 1) % step != 0) { x.Add(s.Times[^1]); y.Add(s.Values[^1] * scale); }
        return new(name, x, y, SeriesKind.Line, slot);
    }
}

/// <summary>A limit, target or average drawn across the plot.</summary>
public sealed record ReferenceLine(string Name, double Value, bool Vertical = false);

/// <summary>A chart without any renderer attached. The web gallery, the desktop gallery and the SVG writer all draw it.</summary>
public sealed record ChartModel(string Title, string XLabel, string YLabel, IReadOnlyList<ChartSeries> Series)
{
    /// <summary>Category names for bar charts; series X values are then indices.</summary>
    public IReadOnlyList<string>? Categories { get; init; }
    public IReadOnlyList<ReferenceLine> References { get; init; } = [];

    /// <summary>Same scale on both axes, for paths and outlines.</summary>
    public bool EqualScale { get; init; }

    /// <summary>Includes zero on the value axis. Bars always do.</summary>
    public bool FromZero { get; init; }

    /// <summary>Data range including bands and reference lines.</summary>
    public (double X0, double X1, double Y0, double Y1) Range()
    {
        double x0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y0 = x0, y1 = x1;
        void y(double v) { if (double.IsFinite(v)) { y0 = Math.Min(y0, v); y1 = Math.Max(y1, v); } }
        foreach (var s in Series)
        {
            foreach (double v in s.X) if (double.IsFinite(v)) { x0 = Math.Min(x0, v); x1 = Math.Max(x1, v); }
            foreach (double v in s.Y) y(v);
            foreach (double v in s.Upper ?? []) y(v);
        }
        foreach (var r in References) if (r.Vertical) { x0 = Math.Min(x0, r.Value); x1 = Math.Max(x1, r.Value); } else y(r.Value);
        if (Categories is not null) (x0, x1) = (-0.5, Categories.Count - 0.5);
        if (FromZero || Series.Any(s => s.Kind == SeriesKind.Bar)) y(0);
        if (!double.IsFinite(x0)) (x0, x1) = (0, 1);
        if (!double.IsFinite(y0)) (y0, y1) = (0, 1);
        if (x1 - x0 < 1e-12) (x0, x1) = (x0 - 0.5, x1 + 0.5);
        if (y1 - y0 < 1e-12) { double pad = Math.Max(Math.Abs(y0) * 0.1, 0.5); (y0, y1) = (y0 - pad, y1 + pad); }
        return (x0, x1, y0, y1);
    }
}

/// <summary>Pixel layout shared by all renderers, so a chart looks the same everywhere.</summary>
public sealed class ChartLayout
{
    public ChartLayout(ChartModel chart, double width, double height)
    {
        var (x0, x1, y0, y1) = chart.Range();
        Left = 62; Right = width - 18; Top = 14; Bottom = height - 46;
        double plotW = Math.Max(10, Right - Left), plotH = Math.Max(10, Bottom - Top);
        if (chart.EqualScale)
        {
            double unit = Math.Max((x1 - x0) * 1.06 / plotW, (y1 - y0) * 1.12 / plotH), cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
            (x0, x1, y0, y1) = (cx - unit * plotW / 2, cx + unit * plotW / 2, cy - unit * plotH / 2, cy + unit * plotH / 2);
            YTicks = Ticks(y0, y1, 5);
        }
        else
        {
            YTicks = Ticks(y0, y1, 5);
            double step = YTicks[1] - YTicks[0];
            if (YTicks[0] > y0 + step * 1e-9) YTicks = [YTicks[0] - step, .. YTicks];
            if (YTicks[^1] < y1 - step * 1e-9) YTicks = [.. YTicks, YTicks[^1] + step];
            (y0, y1) = (YTicks[0], YTicks[^1]);
        }
        (X0, X1, Y0, Y1) = (x0, x1, y0, y1);
        XTicks = chart.Categories is null ? [.. Ticks(x0, x1, Math.Clamp((int)(plotW / 90), 3, 9)).Where(t => t >= x0 - 1e-9 && t <= x1 + 1e-9)] : [.. Enumerable.Range(0, chart.Categories.Count).Select(i => (double)i)];
        YTicks = [.. YTicks.Where(t => t >= y0 - 1e-9 && t <= y1 + 1e-9)];
    }

    public double Left { get; }
    public double Right { get; }
    public double Top { get; }
    public double Bottom { get; }
    public double X0 { get; }
    public double X1 { get; }
    public double Y0 { get; }
    public double Y1 { get; }
    public IReadOnlyList<double> XTicks { get; }
    public IReadOnlyList<double> YTicks { get; private set; }

    public double MapX(double x) => Left + (x - X0) / (X1 - X0) * (Right - Left);
    public double MapY(double y) => Bottom - (y - Y0) / (Y1 - Y0) * (Bottom - Top);

    /// <summary>Round tick values (1, 2 or 5 times a power of ten) that cover the range.</summary>
    public static double[] Ticks(double min, double max, int target)
    {
        double raw = (max - min) / Math.Max(1, target), power = Math.Pow(10, Math.Floor(Math.Log10(raw))), f = raw / power;
        double step = power * (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10);
        long first = (long)Math.Ceiling(min / step - 1e-9), last = (long)Math.Floor(max / step + 1e-9);
        if (last <= first) last = first + 1;
        return [.. Enumerable.Range(0, (int)(last - first + 1)).Select(i => (first + i) * step)];
    }

    /// <summary>Baseline of the name of a horizontal reference line: above the line, or below it where the plot has no room above.</summary>
    public static double ReferenceLabelY(double lineY, double plotTop) => lineY - plotTop < 14 ? lineY + 16 : lineY - 6;

    public static string Label(double v, IReadOnlyList<double> ticks)
    {
        double step = ticks.Count > 1 ? Math.Abs(ticks[1] - ticks[0]) : 1, largest = ticks.Count == 0 ? 0 : ticks.Max(Math.Abs);
        if (Math.Abs(v) < step * 1e-6) return "0";
        if (largest >= 1e6) return (v / 1e6).ToString("0.##", CultureInfo.InvariantCulture) + "M";
        if (largest >= 1e4) return (v / 1e3).ToString("0.##", CultureInfo.InvariantCulture) + "K";
        int digits = Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9), 0, 6);
        return v.ToString("#,0" + (digits > 0 ? "." + new string('0', digits) : ""), CultureInfo.InvariantCulture);
    }
}

/// <summary>
/// Writes a chart as SVG. Colours are CSS variables (<c>--am-1</c> to <c>--am-4</c>, <c>--am-ink</c>, <c>--am-muted</c>,
/// <c>--am-grid</c>, <c>--am-surface</c>) with light-theme fallbacks, so a page can restyle the chart without rendering it again.
/// </summary>
public static class SvgChart
{
    /// <summary>Series colours for light and dark surfaces, checked for colour-vision deficiency and contrast.</summary>
    public static IReadOnlyList<string> Light { get; } = ["#008D98", "#D97F00", "#5B4BB7", "#C2406B"];
    public static IReadOnlyList<string> Dark { get; } = ["#00A0A8", "#C98A1B", "#8F7DEB", "#D65F87"];

    public static string Render(ChartModel chart, int width = 720, int height = 320)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 160);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 120);
        var l = new ChartLayout(chart, width, height);
        var b = new StringBuilder();
        const string muted = "var(--am-muted,#52625F)", ink = "var(--am-ink,#14211F)", grid = "var(--am-grid,#DDE4E2)", surface = "var(--am-surface,#FBFCFB)";
        b.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {width} {height}\" role=\"img\" aria-label=\"{E(chart.Title)}\" font-family=\"Barlow,'Segoe UI',sans-serif\" font-size=\"13\" data-plot=\"{N(l.Left)} {N(l.Top)} {N(l.Right)} {N(l.Bottom)} {R(l.X0)} {R(l.X1)} {R(l.Y0)} {R(l.Y1)}\">");
        foreach (double t in l.YTicks)
        {
            string y = N(l.MapY(t));
            b.Append($"<line x1=\"{N(l.Left)}\" x2=\"{N(l.Right)}\" y1=\"{y}\" y2=\"{y}\" stroke=\"{grid}\"/><text x=\"{N(l.Left - 8)}\" y=\"{N(l.MapY(t) + 4)}\" text-anchor=\"end\" fill=\"{muted}\">{ChartLayout.Label(t, l.YTicks)}</text>");
        }
        for (int i = 0; i < l.XTicks.Count; i++)
        {
            double x = l.MapX(l.XTicks[i]);
            string label = chart.Categories is { } names ? Fit(names[i], (l.Right - l.Left) / names.Count) : ChartLayout.Label(l.XTicks[i], l.XTicks);
            b.Append($"<text x=\"{N(x)}\" y=\"{N(l.Bottom + 18)}\" text-anchor=\"middle\" fill=\"{muted}\">{E(label)}</text>");
        }
        b.Append($"<text x=\"{N((l.Left + l.Right) / 2)}\" y=\"{height - 8}\" text-anchor=\"middle\" fill=\"{muted}\">{E(chart.XLabel)}</text>");
        b.Append($"<text transform=\"translate(14 {N((l.Top + l.Bottom) / 2)}) rotate(-90)\" text-anchor=\"middle\" fill=\"{muted}\">{E(chart.YLabel)}</text>");

        foreach (var s in chart.Series.Where(s => s.Kind == SeriesKind.Band && s.Upper is not null))
        {
            var p = new StringBuilder();
            for (int i = 0; i < s.X.Count; i++) p.Append($"{N(l.MapX(s.X[i]))},{N(l.MapY(s.Upper![i]))} ");
            for (int i = s.X.Count - 1; i >= 0; i--) p.Append($"{N(l.MapX(s.X[i]))},{N(l.MapY(s.Y[i]))} ");
            b.Append($"<polygon points=\"{p}\" fill=\"{Color(s.Slot)}\" fill-opacity=\"0.14\"/>");
        }
        var bars = chart.Series.Where(s => s.Kind == SeriesKind.Bar).ToList();
        for (int k = 0; k < bars.Count; k++) Bars(b, l, bars[k], k, bars.Count, chart);
        foreach (var r in chart.References)
        {
            if (r.Vertical)
                b.Append($"<line x1=\"{N(l.MapX(r.Value))}\" x2=\"{N(l.MapX(r.Value))}\" y1=\"{N(l.Top)}\" y2=\"{N(l.Bottom)}\" stroke=\"{muted}\" stroke-width=\"1.5\" stroke-dasharray=\"6 4\"/><text x=\"{N(l.MapX(r.Value) + 6)}\" y=\"{N(l.Top + 12)}\" fill=\"{ink}\">{E(r.Name)}</text>");
            else
                b.Append($"<line x1=\"{N(l.Left)}\" x2=\"{N(l.Right)}\" y1=\"{N(l.MapY(r.Value))}\" y2=\"{N(l.MapY(r.Value))}\" stroke=\"{muted}\" stroke-width=\"1.5\" stroke-dasharray=\"6 4\"/><text x=\"{N(l.Right - 4)}\" y=\"{N(ChartLayout.ReferenceLabelY(l.MapY(r.Value), l.Top))}\" text-anchor=\"end\" fill=\"{ink}\">{E(r.Name)}</text>");
        }
        foreach (var s in chart.Series)
        {
            if (s.Kind == SeriesKind.Line)
            {
                var d = new StringBuilder(); bool pen = false;
                for (int i = 0; i < s.X.Count; i++)
                {
                    if (!double.IsFinite(s.Y[i])) { pen = false; continue; }
                    d.Append(pen ? 'L' : 'M').Append(N(l.MapX(s.X[i]))).Append(' ').Append(N(l.MapY(s.Y[i])));
                    pen = true;
                }
                b.Append($"<path d=\"{d}\" fill=\"none\" stroke=\"{Color(s.Slot)}\" stroke-width=\"2\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/>");
            }
            else if (s.Kind == SeriesKind.Scatter)
                for (int i = 0; i < s.X.Count; i++)
                    b.Append($"<circle cx=\"{N(l.MapX(s.X[i]))}\" cy=\"{N(l.MapY(s.Y[i]))}\" r=\"4.5\" fill=\"{Color(s.Slot)}\" stroke=\"{surface}\" stroke-width=\"2\"/>");
        }
        return b.Append("</svg>").ToString();
    }

    private static void Bars(StringBuilder b, ChartLayout l, ChartSeries s, int k, int count, ChartModel chart)
    {
        double band = (l.Right - l.Left) / Math.Max(1, chart.Categories?.Count ?? s.X.Count), thick = Math.Min(24, (band * 0.7 - 2 * (count - 1)) / count), group = thick * count + 2 * (count - 1);
        double zero = l.MapY(0);
        for (int i = 0; i < s.X.Count; i++)
        {
            double x = l.MapX(s.X[i]) - group / 2 + k * (thick + 2), y = l.MapY(s.Y[i]), h = Math.Abs(zero - y), r = Math.Min(4, Math.Min(h, thick / 2));
            double sign = y <= zero ? 1 : -1; // rounded only at the data end
            b.Append($"<path d=\"M{N(x)} {N(zero)}V{N(y + sign * r)}Q{N(x)} {N(y)} {N(x + r)} {N(y)}H{N(x + thick - r)}Q{N(x + thick)} {N(y)} {N(x + thick)} {N(y + sign * r)}V{N(zero)}Z\" fill=\"{Color(s.Slot)}\"/>");
        }
    }

    /// <summary>Shortens a category name to the space it has.</summary>
    public static string Fit(string text, double pixels)
    {
        int max = Math.Max(2, (int)(pixels / 6.6));
        return text.Length <= max ? text : text[..(max - 1)].TrimEnd() + "…";
    }

    private static string Color(int slot) => $"var(--am-{slot % 4 + 1},{Light[slot % 4]})";
    private static string N(double v) => Math.Round(v, 1).ToString(CultureInfo.InvariantCulture);
    private static string R(double v) => v.ToString("R", CultureInfo.InvariantCulture);
    private static string E(string s) => WebUtility.HtmlEncode(s);
}
