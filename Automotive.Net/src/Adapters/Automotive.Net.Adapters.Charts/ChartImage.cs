using Automotive.Net.Visualization;
using Matplotlib.Net;
using Matplotlib.Net.Rendering;
using Matplotlib.Net.Styling;
using Visual.Net.Core.Colors;

namespace Automotive.Net.Adapters.Charts;

/// <summary>Saves a chart as PNG, SVG or PDF through Matplotlib.Net.</summary>
public static class ChartImage
{
    /// <param name="path">The extension selects the format.</param>
    public static void Save(ChartModel chart, string path, double widthInches = 9, double heightInches = 4.5)
    {
        var figure = new Figure(widthInches, heightInches, style: PlotStyle.SeabornWhiteGrid());
        var axes = figure.AddSubplot();
        foreach (var s in chart.Series)
        {
            double[] x = [.. s.X], y = [.. s.Y];
            var color = Color.Parse(SvgChart.Light[s.Slot % SvgChart.Light.Count]);
            switch (s.Kind)
            {
                case SeriesKind.Band when s.Upper is not null: axes.FillBetween(x, y, [.. s.Upper], label: s.Name, color: color.WithAlpha(0.15)); break;
                case SeriesKind.Scatter: axes.Scatter(x, y, label: s.Name, color: color); break;
                case SeriesKind.Bar when chart.Categories is { } names: axes.Bar([.. names], y, label: s.Name, color: color); break;
                case SeriesKind.Bar: axes.Bar(x, y, label: s.Name, color: color); break;
                default: axes.Plot(x, y, s.Name, color); break;
            }
        }
        var (x0, x1, _, _) = chart.Range();
        foreach (var r in chart.References.Where(r => !r.Vertical)) axes.Plot([x0, x1], [r.Value, r.Value], r.Name, Color.Parse("#52625F"), style: LineStyle.Dashed);
        axes.SetTitle(chart.Title).SetXLabel(chart.XLabel).SetYLabel(chart.YLabel);
        if (chart.Series.Count + chart.References.Count > 1) axes.Legend();
        figure.Save(path);
    }
}
