using System.Globalization;
using Automotive.Net;
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AutomotiveApp;

public sealed class MainWindow : Window
{
    private readonly ComboBox _vehicle = new() { ItemsSource = VehicleCatalog.All.Select(v => v.DisplayName).ToList(), SelectedIndex = 0, MinWidth = 220 };
    private readonly Slider _speed = new() { Minimum = 40, Maximum = 160, Value = 100, TickFrequency = 5, IsSnapToTickEnabled = true, Width = 260 };
    private readonly TextBlock _speedText = new() { VerticalAlignment = VerticalAlignment.Center, Width = 80 };
    private readonly TextBlock _metrics = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Plot _plot = new();

    public MainWindow()
    {
        (Title, Width, Height) = ("AutomotiveApp", 960, 640);
        var inputs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { _vehicle, _speed, _speedText } };
        var root = new DockPanel { Margin = new(24), Children = { inputs, _metrics, _plot } };
        DockPanel.SetDock(inputs, Dock.Top); DockPanel.SetDock(_metrics, Dock.Top);
        _metrics.Margin = new(0, 16);
        Content = root;
        _vehicle.SelectionChanged += (_, _) => Run();
        _speed.ValueChanged += (_, _) => Run();
        Run();
    }

    private void Run()
    {
        _speedText.Text = $"{_speed.Value:0} km/h";
        var run = new SimulationRunner().Run(VehicleScenario.AccelerationAndBraking(VehicleCatalog.All[_vehicle.SelectedIndex], _speed.Value));
        _metrics.Text = string.Join("    ", run.Metrics.Select(m => string.Create(CultureInfo.InvariantCulture, $"{m.Name}: {m.Value:0.0} {m.Unit}")));
        _plot.Chart = new("Speed", "Time (s)", "Speed (km/h)", [ChartSeries.From(run.Signals[SimulationSignals.Speed], "Speed")]);
        _plot.InvalidateVisual();
    }

    /// <summary>Draws the lines of a chart. The desktop gallery in the Automotive.Net repository has a complete control.</summary>
    private sealed class Plot : Control
    {
        public ChartModel? Chart { get; set; }

        public override void Render(DrawingContext g)
        {
            if (Chart is null || Bounds.Width < 200 || Bounds.Height < 120) return;
            var l = new ChartLayout(Chart, Bounds.Width, Bounds.Height);
            FormattedText Text(string s) => new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Typeface.Default, 13, Brushes.Gray);
            var grid = new Pen(Brushes.Gray, 0.4);
            foreach (double y in l.YTicks) { g.DrawLine(grid, new(l.Left, l.MapY(y)), new(l.Right, l.MapY(y))); var t = Text(ChartLayout.Label(y, l.YTicks)); g.DrawText(t, new(l.Left - 8 - t.Width, l.MapY(y) - t.Height / 2)); }
            foreach (double x in l.XTicks) { var t = Text(ChartLayout.Label(x, l.XTicks)); g.DrawText(t, new(l.MapX(x) - t.Width / 2, l.Bottom + 6)); }
            var label = Text($"{Chart.YLabel}, {Chart.XLabel}"); g.DrawText(label, new((l.Left + l.Right - label.Width) / 2, Bounds.Height - label.Height));
            foreach (var s in Chart.Series)
                g.DrawGeometry(null, new Pen(new SolidColorBrush(Color.Parse(SvgChart.Light[s.Slot % 4])), 2), new PolylineGeometry(s.X.Zip(s.Y, (x, y) => new Point(l.MapX(x), l.MapY(y))).ToList(), false));
        }
    }
}
