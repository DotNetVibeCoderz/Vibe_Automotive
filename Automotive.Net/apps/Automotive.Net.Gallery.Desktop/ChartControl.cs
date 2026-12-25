using System.Globalization;
using Automotive.Net.Visualization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;

namespace Automotive.Net.Gallery.Desktop;

/// <summary>Draws a <see cref="ChartModel"/> with the same layout as the web gallery, and shows values under the pointer.</summary>
public sealed class ChartControl : Control
{
    private readonly ChartModel _chart;
    private Point? _pointer;

    public ChartControl(ChartModel chart)
    {
        _chart = chart;
        Height = chart.EqualScale ? 420 : 300;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        Avalonia.Automation.AutomationProperties.SetName(this, chart.Title);
    }

    private bool Dark => ActualThemeVariant == ThemeVariant.Dark;
    public static Color SeriesColor(int slot, bool dark) => Color.Parse((dark ? SvgChart.Dark : SvgChart.Light)[slot % 4]);
    private IBrush Brush(string light, string dark) => new SolidColorBrush(Color.Parse(Dark ? dark : light));

    protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); _pointer = e.GetPosition(this); InvalidateVisual(); }
    protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); _pointer = null; InvalidateVisual(); }

    public override void Render(DrawingContext g)
    {
        if (Bounds.Width < 160 || Bounds.Height < 120) return;
        g.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size)); // makes the whole area react to the pointer
        var l = new ChartLayout(_chart, Bounds.Width, Bounds.Height);
        IBrush ink = Brush("#14211F", "#E8EEEC"), muted = Brush("#52625F", "#A0B0AC"), surface = Brush("#FBFCFB", "#16211F");
        var grid = new Pen(Brush("#DDE4E2", "#293835"));
        FormattedText Text(string s, IBrush b, double size = 13, FontWeight weight = FontWeight.Normal) =>
            new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(TextElementFont, weight: weight), size, b);

        foreach (double t in l.YTicks)
        {
            double y = Math.Round(l.MapY(t)) + 0.5;
            g.DrawLine(grid, new(l.Left, y), new(l.Right, y));
            var label = Text(ChartLayout.Label(t, l.YTicks), muted);
            g.DrawText(label, new(l.Left - 8 - label.Width, y - label.Height / 2));
        }
        for (int i = 0; i < l.XTicks.Count; i++)
        {
            string s = _chart.Categories is { } names ? SvgChart.Fit(names[i], (l.Right - l.Left) / names.Count) : ChartLayout.Label(l.XTicks[i], l.XTicks);
            var label = Text(s, muted);
            g.DrawText(label, new(l.MapX(l.XTicks[i]) - label.Width / 2, l.Bottom + 6));
        }
        var xLabel = Text(_chart.XLabel, muted);
        g.DrawText(xLabel, new((l.Left + l.Right - xLabel.Width) / 2, Bounds.Height - xLabel.Height - 2));
        var yLabel = Text(_chart.YLabel, muted);
        using (g.PushTransform(Matrix.CreateRotation(-Math.PI / 2) * Matrix.CreateTranslation(2, (l.Top + l.Bottom + yLabel.Width) / 2))) g.DrawText(yLabel, default);

        Point At(ChartSeries s, int i, IReadOnlyList<double>? y = null) => new(l.MapX(s.X[i]), l.MapY((y ?? s.Y)[i]));
        foreach (var s in _chart.Series.Where(s => s.Kind == SeriesKind.Band && s.Upper is not null))
        {
            var shape = new StreamGeometry();
            using (var c = shape.Open())
            {
                c.BeginFigure(At(s, 0, s.Upper), true);
                for (int i = 1; i < s.X.Count; i++) c.LineTo(At(s, i, s.Upper));
                for (int i = s.X.Count - 1; i >= 0; i--) c.LineTo(At(s, i));
                c.EndFigure(true);
            }
            g.DrawGeometry(new SolidColorBrush(SeriesColor(s.Slot, Dark), 0.18), null, shape);
        }
        var bars = _chart.Series.Where(s => s.Kind == SeriesKind.Bar).ToList();
        for (int k = 0; k < bars.Count; k++)
        {
            var s = bars[k];
            double band = (l.Right - l.Left) / Math.Max(1, _chart.Categories?.Count ?? s.X.Count), thick = Math.Min(24, (band * 0.7 - 2 * (bars.Count - 1)) / bars.Count), group = thick * bars.Count + 2 * (bars.Count - 1);
            for (int i = 0; i < s.X.Count; i++)
            {
                double x = l.MapX(s.X[i]) - group / 2 + k * (thick + 2), y = l.MapY(s.Y[i]), zero = l.MapY(0), r = Math.Min(4, Math.Min(Math.Abs(zero - y), thick / 2));
                var corners = y <= zero ? new CornerRadius(r, r, 0, 0) : new CornerRadius(0, 0, r, r);
                g.DrawRectangle(new SolidColorBrush(SeriesColor(s.Slot, Dark)), null, new RoundedRect(new Rect(x, Math.Min(y, zero), thick, Math.Abs(zero - y)), corners));
            }
        }
        var dashed = new Pen(muted, 1.5, new DashStyle([4, 3], 0));
        foreach (var r in _chart.References)
        {
            var label = Text(r.Name, ink, 13);
            if (r.Vertical)
            {
                double x = l.MapX(r.Value);
                g.DrawLine(dashed, new(x, l.Top), new(x, l.Bottom));
                g.DrawText(label, new(x + 6 + label.Width > l.Right ? x - 6 - label.Width : x + 6, l.Top));
            }
            else
            {
                double y = l.MapY(r.Value);
                g.DrawLine(dashed, new(l.Left, y), new(l.Right, y));
                g.DrawText(label, new(l.Right - 4 - label.Width, y - l.Top < 14 ? y + 2 : y - label.Height - 2));
            }
        }
        foreach (var s in _chart.Series)
        {
            var brush = new SolidColorBrush(SeriesColor(s.Slot, Dark));
            if (s.Kind == SeriesKind.Line)
            {
                var line = new StreamGeometry();
                using (var c = line.Open())
                {
                    bool pen = false;
                    for (int i = 0; i < s.X.Count; i++)
                    {
                        if (!double.IsFinite(s.Y[i])) { if (pen) c.EndFigure(false); pen = false; continue; }
                        if (pen) c.LineTo(At(s, i)); else c.BeginFigure(At(s, i), false);
                        pen = true;
                    }
                    if (pen) c.EndFigure(false);
                }
                g.DrawGeometry(null, new Pen(brush, 2, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), line);
            }
            else if (s.Kind == SeriesKind.Scatter)
                for (int i = 0; i < s.X.Count; i++) g.DrawEllipse(brush, new Pen(surface, 2), At(s, i), 4.5, 4.5);
        }
        if (_pointer is { } p) Inspect(g, l, p, Text, ink, muted, surface);
    }

    private FontFamily TextElementFont => GetValue(Avalonia.Controls.Documents.TextElement.FontFamilyProperty);

    private void Inspect(DrawingContext g, ChartLayout l, Point p, Func<string, IBrush, double, FontWeight, FormattedText> text, IBrush ink, IBrush muted, IBrush surface)
    {
        if (p.X < l.Left - 10 || p.X > l.Right + 10 || p.Y < l.Top - 10 || p.Y > l.Bottom + 10) return;
        var all = _chart.Series.SelectMany(s => Enumerable.Range(0, s.X.Count).Select(i => (Series: s, Index: i)));
        bool ordered = _chart.Series.All(s => s.Kind != SeriesKind.Scatter && s.X.Zip(s.X.Skip(1)).All(q => q.First <= q.Second));
        List<(ChartSeries Series, int Index)> hits;
        if (ordered)
        {
            var nearest = all.MinBy(h => Math.Abs(l.MapX(h.Series.X[h.Index]) - p.X));
            if (nearest.Series is null) return;
            double x = nearest.Series.X[nearest.Index];
            hits = [.. _chart.Series.Where(s => s.X.Count > 0).Select(s => (s, Enumerable.Range(0, s.X.Count).MinBy(i => Math.Abs(s.X[i] - x)))).Where(h => Math.Abs(l.MapX(h.s.X[h.Item2]) - l.MapX(x)) < 6)];
            if (_chart.Categories is null) g.DrawLine(new Pen(muted), new(l.MapX(x), l.Top), new(l.MapX(x), l.Bottom));
        }
        else
        {
            double Away((ChartSeries Series, int Index) h) => Math.Pow(l.MapX(h.Series.X[h.Index]) - p.X, 2) + Math.Pow(l.MapY(h.Series.Y[h.Index]) - p.Y, 2);
            hits = [.. all.OrderBy(Away).Take(1).Where(h => Away(h) < 900)];
        }
        if (hits.Count is 0) return;
        static string F(double v) => v.ToString(Math.Abs(v) >= 1000 ? "0" : Math.Abs(v) >= 100 ? "0.0" : "0.##", CultureInfo.InvariantCulture);
        foreach (var (s, i) in hits.Where(h => h.Series.Kind != SeriesKind.Bar))
            g.DrawEllipse(new SolidColorBrush(SeriesColor(s.Slot, Dark)), new Pen(surface, 2), new(l.MapX(s.X[i]), l.MapY(s.Y[i])), 5, 5);
        double at = hits[0].Series.X[hits[0].Index];
        var head = text(_chart.Categories is { } names ? names[(int)Math.Round(at)] : $"{_chart.XLabel}: {F(at)}", muted, 13, FontWeight.Normal);
        var rows = hits.Select(h => (h.Series, Value: text(h.Series.Upper is { } u ? $"{F(h.Series.Y[h.Index])} - {F(u[h.Index])}" : F(h.Series.Y[h.Index]), ink, 14, FontWeight.SemiBold), Name: text(h.Series.Name, ink, 14, FontWeight.Normal))).ToList();
        double w = Math.Max(head.Width, rows.Max(r => 22 + r.Value.Width + 8 + r.Name.Width)) + 20, h = 14 + 20 * (rows.Count + 1);
        double left = p.X + 16 + w > Bounds.Width ? p.X - 16 - w : p.X + 16, top = Math.Clamp(p.Y - h / 2, 0, Math.Max(0, Bounds.Height - h));
        g.DrawRectangle(surface, new Pen(muted), new Rect(left, top, w, h));
        g.DrawText(head, new(left + 10, top + 6));
        for (int i = 0; i < rows.Count; i++)
        {
            double y = top + 26 + 20 * i;
            g.FillRectangle(new SolidColorBrush(SeriesColor(rows[i].Series.Slot, Dark)), new Rect(left + 10, y + 8, 14, 3));
            g.DrawText(rows[i].Value, new(left + 32, y)); g.DrawText(rows[i].Name, new(left + 40 + rows[i].Value.Width, y));
        }
    }
}
