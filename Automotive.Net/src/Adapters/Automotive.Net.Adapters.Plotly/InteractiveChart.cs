using Automotive.Net.Visualization;
using Plotly.Net;
using Plotly.Net.Traces;
using Visual.Net.Core.Colors;

namespace Automotive.Net.Adapters.Plotly;

/// <summary>Turns a chart into an interactive Plotly page with zoom, hover values and image download.</summary>
public static class InteractiveChart
{
    /// <summary>Writes an HTML page. It loads plotly.js from its content delivery network, so viewing needs internet access.</summary>
    public static void Save(ChartModel chart, string path) => ToFigure(chart).Save(path);

    public static PlotlyFigure ToFigure(ChartModel chart)
    {
        var figure = new PlotlyFigure().WithTitle(chart.Title);
        figure.Layout.XAxis.Title = chart.XLabel; figure.Layout.YAxis.Title = chart.YLabel;
        figure.Layout.ShowLegend = chart.Series.Count + chart.References.Count > 1;
        if (chart.EqualScale) figure.Layout.YAxis.ScaleAnchor = "x";
        foreach (var s in chart.Series)
        {
            var color = Color.Parse(SvgChart.Light[s.Slot % SvgChart.Light.Count]);
            double[] x = [.. s.X], y = [.. s.Y];
            if (s.Kind == SeriesKind.Bar)
            {
                var bar = figure.Add(new Bar { Name = s.Name, X = chart.Categories is { } names ? x.Select(i => names[(int)Math.Round(i)]).ToArray() : x, Y = y });
                bar.Marker.Color = color;
            }
            else if (s.Kind == SeriesKind.Band && s.Upper is { } upper)
            {
                // One closed outline: up along the upper edge, back along the lower edge.
                var band = figure.Add(new Scatter { Name = s.Name, X = x.Concat(x.Reverse()).ToArray(), Y = upper.Concat(y.Reverse()).ToArray(), Mode = ScatterMode.Lines, Fill = "toself", FillColor = color.WithAlpha(0.15) });
                band.Line.Width = 0;
            }
            else
            {
                var trace = figure.Add(new Scatter { Name = s.Name, X = x, Y = y, Mode = s.Kind == SeriesKind.Scatter ? ScatterMode.Markers : ScatterMode.Lines });
                trace.Line.Color = color; trace.Marker.Color = color;
            }
        }
        var (x0, x1, y0, y1) = chart.Range();
        foreach (var r in chart.References)
        {
            double[] x = r.Vertical ? [r.Value, r.Value] : [x0, x1], y = r.Vertical ? [y0, y1] : [r.Value, r.Value];
            var line = figure.Add(new Scatter { Name = r.Name, X = x, Y = y, Mode = ScatterMode.Lines });
            line.Line.Color = Color.Parse("#52625F"); line.With("line.dash", "dash");
        }
        return figure;
    }
}
