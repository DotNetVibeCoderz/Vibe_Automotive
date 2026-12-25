# Automotive.Net.Adapters.Plotly

[All packages](README.md)

## InteractiveChart

`static class` in `Automotive.Net.Adapters.Plotly`

Turns a chart into an interactive Plotly page with zoom, hover values and image download.

| Member | Description |
|---|---|
| `void Save(ChartModel chart, string path)` | Writes an HTML page. It loads plotly.js from its content delivery network, so viewing needs internet access. |
| `PlotlyFigure ToFigure(ChartModel chart)` |  |
