using System.Globalization;
using Automotive.Net.Core;
using Automotive.Net.Visualization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Automotive.Net.Gallery.Desktop;

public sealed class MainWindow : Window
{
    private readonly GalleryCatalog _catalog;
    private readonly List<string> _pluginProblems = [];
    private readonly StartOptions _options;
    private readonly TreeView _tree = new() { Background = Brushes.Transparent };
    private readonly TextBox _search = new() { Margin = new(14, 14, 14, 8) };
    private readonly StackPanel _inputs = new() { Spacing = 14 };
    private readonly StackPanel _results = new() { Spacing = 20 };
    private readonly TextBlock _title = new() { Classes = { "h1" }, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _summary = new() { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap, FontSize = 17 };
    private readonly SelectableTextBlock _code = new() { FontFamily = new("Cascadia Code, Consolas, DejaVu Sans Mono, monospace"), FontSize = 13, LineHeight = 21 };
    private string _language;
    private GallerySample _sample;
    private Dictionary<string, string> _values = [];
    private SceneView? _stage;
    private CancellationTokenSource? _running;
    private Exception? _failure;

    public MainWindow() : this(new(null, "en", null, null)) { }

    public MainWindow(StartOptions options)
    {
        _options = options;
        _language = options.Language;
        _catalog = new(GalleryCatalog.LoadPlugins(Path.Combine(AppContext.BaseDirectory, "plugins"), (file, reason) => _pluginProblems.Add($"{file}: {reason}")));
        _sample = _catalog.Find(options.Sample ?? "vehicle-model") ?? _catalog.All[0];
        Title = "Automotive.Net Gallery";
        Icon = new(Avalonia.Platform.AssetLoader.Open(new Uri("avares://Automotive.Net.Gallery.Desktop/Assets/icon.ico")));
        (Width, Height, MinWidth, MinHeight) = (1440, 940, 900, 600);
        _tree.SelectionChanged += (_, _) => { if ((_tree.SelectedItem as TreeViewItem)?.Tag is GallerySample s && s != _sample) Open(s); };
        _search.TextChanged += (_, _) => FillTree();
        ActualThemeVariantChanged += (_, _) => ShowCode();
        Build();
        Opened += async (_, _) =>
        {
            await Run(0);
            if (_options.Screenshot is { } path) await Screenshot(path);
            else if (_options.Check) await Check();
        };
    }

    private string T(string en, string id) => _language == "id" ? id : en;
    private string T(LocalizedText text) => text.Get(_language);

    private static TextBlock Paragraph(string text, params string[] classes) { var b = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }; b.Classes.AddRange(classes); return b; }
    private IDisposable Themed(Control c, AvaloniaProperty p, string key) => c.Bind(p, this.GetResourceObservable(key));

    private void Build()
    {
        // Controls that survive a language change must leave their old parent first.
        foreach (var c in new Control[] { _tree, _search, _inputs, _results, _title, _summary }) (c.Parent as Panel)?.Children.Remove(c);
        _stage = null;

        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { Marker(28), new TextBlock { Text = "Automotive.Net", Classes = { "h2" }, VerticalAlignment = VerticalAlignment.Center } } };
        var language = new Button { Content = _language == "id" ? "English" : "Bahasa Indonesia", Classes = { "quiet" } };
        language.Click += async (_, _) => { _language = _language == "id" ? "en" : "id"; Build(); await Run(0); };
        var theme = new Button { Content = T("Light or dark", "Terang atau gelap"), Classes = { "quiet" } };
        theme.Click += (_, _) => Application.Current!.RequestedThemeVariant = ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
        var tools = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { language, theme } };
        var bar = new Border { Padding = new(20, 10), BorderThickness = new(0, 0, 0, 1), Child = new Panel { Children = { brand, tools } } };
        Themed(bar, Border.BackgroundProperty, "Surface"); Themed(bar, Border.BorderBrushProperty, "Line");

        _search.PlaceholderText = T("Search samples", "Cari contoh");
        var menuPanel = new DockPanel { Children = { _search, _tree } };
        DockPanel.SetDock(_search, Dock.Top);
        var menu = new Border { Width = 290, BorderThickness = new(0, 0, 1, 0), Child = menuPanel };
        Themed(menu, Border.BackgroundProperty, "Surface"); Themed(menu, Border.BorderBrushProperty, "Line");

        var inputPanel = new Border { Classes = { "panel" }, Width = 300, VerticalAlignment = VerticalAlignment.Top, BorderThickness = new(0, 5, 0, 0), BorderBrush = new SolidColorBrush(Color.Parse("#F2B705")), Child = new ScrollViewer { Content = new Panel { Children = { _inputs } } }, Margin = new(0, 0, 32, 0) };
        var heading = new StackPanel { Spacing = 6, Margin = new(32, 24, 32, 20), Children = { _title, _summary } };
        var body = new ScrollViewer { Content = new Panel { Margin = new(32, 0, 28, 32), Children = { _results } } };

        var main = new DockPanel { Children = { heading, inputPanel, body } };
        DockPanel.SetDock(heading, Dock.Top); DockPanel.SetDock(inputPanel, Dock.Right);
        var root = new DockPanel { Children = { bar, menu, main } };
        DockPanel.SetDock(bar, Dock.Top); DockPanel.SetDock(menu, Dock.Left);
        Content = root;
        FillTree();
        FillInputs();
    }

    /// <summary>The centre-of-gravity marker, used as the logo.</summary>
    private static Panel Marker(double size) => new()
    {
        Width = size, Height = size,
        Children =
        {
            new Avalonia.Controls.Shapes.Ellipse { Fill = Brushes.White },
            new Avalonia.Controls.Shapes.Ellipse { Fill = new SolidColorBrush(Color.Parse("#14211F")), Margin = new(1.5) },
            new Avalonia.Controls.Shapes.Path { Margin = new(3.5), Stretch = Stretch.Uniform, Fill = new SolidColorBrush(Color.Parse("#F2B705")), Data = Geometry.Parse("M10,10 L10,0 A10,10 0 0 0 0,10 Z M10,10 L10,20 A10,10 0 0 0 20,10 Z") },
        },
    };

    private void FillTree()
    {
        string query = _search.Text?.Trim() ?? "";
        var groups = _catalog.All.Where(s => query is "" || $"{s.Id} {T(s.Title)} {T(s.Summary)} {T(s.Workspace.Name)}".Contains(query, StringComparison.OrdinalIgnoreCase)).GroupBy(s => s.Workspace).ToList();
        TreeViewItem? selected = null;
        _tree.ItemsSource = groups.Count is 0
            ? [new TreeViewItem { Header = Paragraph(T("No sample matches. Try another word, for example battery or CAN.", "Tidak ada contoh yang cocok. Coba kata lain, misalnya baterai atau CAN."), "muted"), IsEnabled = false }]
            : groups.Select(g => new TreeViewItem
            {
                Header = new TextBlock { Text = T(g.Key.Name), FontWeight = FontWeight.SemiBold }, IsExpanded = query.Length > 0 || g.Key == _sample.Workspace,
                ItemsSource = g.Select(s => { var item = new TreeViewItem { Header = new TextBlock { Text = T(s.Title), TextWrapping = TextWrapping.Wrap, MaxWidth = 215 }, Tag = s }; if (s == _sample) selected = item; return item; }).ToList(),
            }).ToList();
        if (selected is not null) _tree.SelectedItem = selected;
    }

    private void Open(GallerySample sample)
    {
        _sample = sample;
        _values = [];
        _stage = null;
        FillInputs();
        _ = Run(0);
    }

    private void FillInputs()
    {
        _title.Text = T(_sample.Title);
        _summary.Text = T(_sample.Summary);
        _inputs.Children.Clear();
        _inputs.Children.Add(Paragraph(T("Inputs", "Input"), "h2"));
        var input = _sample.Input(_values, _language);
        foreach (var p in _sample.Parameters)
        {
            if (p is NumberParameter n)
            {
                var value = new TextBlock { Classes = { "muted" }, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Text = $"{input[p.Id]} {n.Unit}" };
                var slider = new Slider { Minimum = n.Min, Maximum = n.Max, SmallChange = n.Step, LargeChange = n.Step * 5, TickFrequency = n.Step, IsSnapToTickEnabled = true, Value = input.Number(p.Id) };
                Avalonia.Automation.AutomationProperties.SetName(slider, T(p.Label));
                slider.ValueChanged += (_, e) =>
                {
                    string next = p.Normalize(e.NewValue.ToString(CultureInfo.InvariantCulture));
                    if (_values.GetValueOrDefault(p.Id, p.Default) == next) return;
                    _values[p.Id] = next; value.Text = $"{next} {n.Unit}";
                    _ = Run(90);
                };
                var row = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 10 };
                var label = Paragraph(T(p.Label)); label.FontWeight = FontWeight.Medium;
                Grid.SetColumn(value, 1);
                row.Children.AddRange([label, value]);
                _inputs.Children.Add(new StackPanel { Children = { row, slider } });
            }
            else if (p is ChoiceParameter c)
            {
                var box = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = c.Options.Select(o => T(o.Name)).ToList(), SelectedIndex = c.Options.ToList().FindIndex(o => o.Value == input[p.Id]) };
                Avalonia.Automation.AutomationProperties.SetName(box, T(p.Label));
                box.SelectionChanged += (_, _) => { if (box.SelectedIndex < 0) return; _values[p.Id] = c.Options[box.SelectedIndex].Value; _ = Run(0); };
                var label = Paragraph(T(p.Label)); label.FontWeight = FontWeight.Medium;
                _inputs.Children.Add(new StackPanel { Spacing = 6, Children = { label, box } });
            }
        }
        var reset = new Button { Content = T("Reset inputs", "Kembalikan input"), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        reset.Click += (_, _) => { _values = []; FillInputs(); _ = Run(0); };
        _inputs.Children.Add(reset);
        foreach (string problem in _pluginProblems) _inputs.Children.Add(Paragraph(T($"Plugin skipped. {problem}", $"Plugin dilewati. {problem}"), "muted"));
    }

    /// <summary>Runs the sample off the interface thread. A newer change replaces an older run.</summary>
    private async Task Run(int delay)
    {
        _running?.Cancel();
        var source = _running = new CancellationTokenSource();
        var sample = _sample;
        var input = sample.Input(_values, _language);
        try
        {
            if (delay > 0) await Task.Delay(delay, source.Token);
            var output = await Task.Run(() => sample.Run(input, source.Token), source.Token);
            if (!source.IsCancellationRequested) Show(output);
        }
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            if (source.IsCancellationRequested) return;
            _results.Children.Clear(); _stage = null; _failure = e;
            _results.Children.Add(Paragraph(T($"These inputs do not work together: {e.Message} Change one of them or reset the inputs.", $"Kombinasi input ini tidak dapat dihitung: {e.Message} Ubah salah satunya atau kembalikan input.")));
        }
    }

    private void Show(SampleOutput o)
    {
        // Keep the 3D view between runs: creating a renderer takes longer than changing the scene.
        while (_results.Children.Count > 0 && _results.Children[^1] != _stage) _results.Children.RemoveAt(_results.Children.Count - 1);
        if (o.Scene is { } scene)
        {
            if (_stage is null) _results.Children.Add(_stage = new SceneView(T));
            _stage.Show(scene);
        }
        else { _results.Children.Clear(); _stage = null; }

        var metrics = new WrapPanel();
        foreach (var m in o.Metrics)
        {
            var value = new TextBlock { Classes = { "value" }, TextWrapping = TextWrapping.Wrap };
            value.Inlines!.Add(new Run(m.Value));
            if (m.Unit is not "") value.Inlines.Add(new Run(" " + m.Unit) { FontSize = 15, FontWeight = FontWeight.Normal });
            var cell = new Border { Width = 152, Margin = new(0, 0, 18, 0), Padding = new(0, 9), BorderThickness = new(0, 0, 0, 1), Child = new StackPanel { Children = { Paragraph(m.Label, "muted"), value } } };
            Themed(cell, Border.BorderBrushProperty, "Line");
            metrics.Children.Add(cell);
        }
        _results.Children.Add(metrics);
        if (o.Image is { } image) _results.Children.Add(Panel(Picture(image), Paragraph(image.Description, "muted")));
        foreach (var chart in o.Charts) _results.Children.Add(Chart(chart));
        if (o.Document is { } document) _results.Children.Add(Panel([.. Document(document)]));
        foreach (var table in o.Tables.Where(t => t.Rows.Count > 0)) _results.Children.Add(Panel(Paragraph(table.Title, "h2"), Table(table.Columns, table.Rows)));
        if (o.Note is { } note) _results.Children.Add(new Border { BorderThickness = new(5, 0, 0, 0), BorderBrush = new SolidColorBrush(Color.Parse("#F2B705")), Padding = new(14, 0, 0, 0), Child = Paragraph(note) });

        var copy = new Button { Content = T("Copy code", "Salin kode"), HorizontalAlignment = HorizontalAlignment.Right };
        copy.Click += async (_, _) =>
        {
            if (Clipboard is { } clipboard) await clipboard.SetTextAsync(_sample.CodeFor(_sample.Input(_values, _language)));
            copy.Content = T("Copied", "Tersalin");
            await Task.Delay(1800);
            copy.Content = T("Copy code", "Salin kode");
        };
        (_code.Parent as ContentControl)?.SetValue(ContentControl.ContentProperty, null);
        _results.Children.Add(Panel(new Panel { Children = { Paragraph(T("The code that ran", "Kode yang dijalankan"), "h2"), copy } }, new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _code }));
        ShowCode();
        _results.Children.Add(Paragraph(T(AutomotiveNet.Credits, AutomotiveNet.CreditsId)));
        _results.Children.Add(Paragraph(T("Simulated data. Results support engineering work and are not a certification.", "Data simulasi. Hasilnya membantu pekerjaan rekayasa dan bukan sertifikasi."), "muted"));
    }

    private static Border Panel(params Control[] children)
    {
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.AddRange(children);
        return new Border { Classes = { "panel" }, Child = stack };
    }

    private Border Chart(ChartModel chart)
    {
        var parts = new List<Control> { Paragraph(chart.Title, "h2") };
        if (chart.Series.Count > 1)
        {
            var legend = new WrapPanel();
            foreach (var s in chart.Series)
            {
                bool line = s.Kind == SeriesKind.Line;
                var key = new Border { Width = line ? 18 : 11, Height = line ? 3 : 11, CornerRadius = new(s.Kind == SeriesKind.Scatter ? 6 : 1.5), VerticalAlignment = VerticalAlignment.Center, Opacity = s.Kind == SeriesKind.Band ? 0.3 : 1 };
                void Paint() => key.Background = new SolidColorBrush(ChartControl.SeriesColor(s.Slot, ActualThemeVariant == ThemeVariant.Dark));
                Paint(); key.ActualThemeVariantChanged += (_, _) => Paint();
                legend.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, Margin = new(0, 0, 20, 0), Children = { key, new TextBlock { Text = s.Name } } });
            }
            parts.Add(legend);
        }
        parts.Add(new ChartControl(chart));
        static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        var expander = new Expander { Header = T("Show as table", "Tampilkan sebagai tabel"), HorizontalAlignment = HorizontalAlignment.Stretch };
        expander.Expanded += (_, _) => expander.Content ??= Table([T("Series", "Seri"), chart.XLabel is "" ? "Item" : chart.XLabel, chart.YLabel],
            [.. chart.Series.SelectMany(s => Enumerable.Range(0, s.X.Count).Where(i => i % Math.Max(1, s.X.Count / 40) == 0).Select(i => (IReadOnlyList<string>)[s.Name, chart.Categories is { } c && s.Kind == SeriesKind.Bar ? c[(int)Math.Round(s.X[i])] : F(s.X[i]), F(s.Y[i]) + (s.Upper is { } u ? $" - {F(u[i])}" : "")]))]);
        parts.Add(expander);
        return Panel([.. parts]);
    }

    private Control Table(IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        // Wide text gets more room than numbers.
        var widths = columns.Select((c, i) => Math.Clamp(rows.Select(r => r[i].Length).Append(c.Length).Max(), 6, 44));
        var grid = new Grid { ColumnDefinitions = [.. widths.Select(w => new ColumnDefinition(w, GridUnitType.Star))] };
        for (int r = -1; r < rows.Count; r++)
        {
            grid.RowDefinitions.Add(new(GridLength.Auto));
            for (int c = 0; c < columns.Count; c++)
            {
                var text = Paragraph(r < 0 ? columns[c] : rows[r][c]);
                if (r < 0) text.FontWeight = FontWeight.SemiBold;
                var cell = new Border { Padding = new(0, 7, 14, 7), BorderThickness = new(0, 0, 0, 1), Child = text };
                Themed(cell, Border.BorderBrushProperty, "Line");
                Grid.SetRow(cell, r + 1); Grid.SetColumn(cell, c);
                grid.Children.Add(cell);
            }
        }
        return rows.Count <= 14 ? grid : new ScrollViewer { MaxHeight = 440, Content = grid };
    }

    private static Viewbox Picture(OutputImage image)
    {
        using var stream = new MemoryStream(image.Png);
        var canvas = new Canvas { Width = image.Width, Height = image.Height, Children = { new Image { Source = new Bitmap(stream), Width = image.Width, Height = image.Height } } };
        foreach (var m in image.Marks)
        {
            var box = new Border { Width = m.Width + 8, Height = m.Height + 8, BorderBrush = new SolidColorBrush(Color.Parse("#F2B705")), BorderThickness = new(2), CornerRadius = new(2) };
            Canvas.SetLeft(box, m.X - 4); Canvas.SetTop(box, m.Y - 4);
            canvas.Children.Add(box);
        }
        return new Viewbox { MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Left, Child = canvas };
    }

    /// <summary>Shows the headings, lists and tables that the library reports use.</summary>
    private IEnumerable<Control> Document(string markdown)
    {
        static string Plain(string s) => s.Replace("**", "", StringComparison.Ordinal).Trim().Trim('_', '*');
        string[] lines = markdown.ReplaceLineEndings("\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line is "") continue;
            if (line[0] == '|')
            {
                var rows = new List<string[]>();
                for (; i < lines.Length && lines[i].Trim().StartsWith('|'); i++) rows.Add([.. lines[i].Trim().Trim('|').Split('|').Select(Plain)]);
                i--;
                rows.RemoveAll(r => r.All(c => c.Trim('-', ':', ' ') is "") && r.Any(c => c.Contains('-')));
                int width = rows.Max(r => r.Length);
                yield return Table([.. rows[0].Concat(Enumerable.Repeat("", width - rows[0].Length))], [.. rows.Skip(1).Select(r => (IReadOnlyList<string>)[.. r, .. Enumerable.Repeat("", width - r.Length)])]);
            }
            else if (line[0] == '#') yield return Paragraph(Plain(line.TrimStart('#')), "h2");
            else yield return Paragraph(line.StartsWith("- ", StringComparison.Ordinal) ? "•  " + Plain(line[2..]) : Plain(line));
        }
    }

    private void ShowCode()
    {
        bool dark = ActualThemeVariant == ThemeVariant.Dark;
        _code.Inlines = [];
        foreach (var (text, kind) in CodeHighlighter.Split(_sample.CodeFor(_sample.Input(_values, _language))))
        {
            var run = new Run(text);
            string? color = kind switch
            {
                CodeKind.Keyword => dark ? "#5CC3CA" : "#0B6871", CodeKind.Type => dark ? "#B3A6F5" : "#5B4BB7", CodeKind.Text => dark ? "#E3B061" : "#96500A",
                CodeKind.Number => dark ? "#EE93B0" : "#A32F58", CodeKind.Comment => dark ? "#8FA09C" : "#5D6D6A", _ => null,
            };
            if (color is not null) run.Foreground = new SolidColorBrush(Color.Parse(color));
            _code.Inlines.Add(run);
        }
    }

    private async Task Screenshot(string path)
    {
        await Task.Delay(1500);
        _stage?.Freeze(0.42);
        await Task.Delay(700);
        using var bitmap = new RenderTargetBitmap(new PixelSize((int)Bounds.Width, (int)Bounds.Height));
        bitmap.Render(this);
        bitmap.Save(path, new PngBitmapEncoderOptions());
        Close();
    }

    private async Task Check()
    {
        int failures = 0;
        foreach (var sample in _catalog.All)
        {
            _failure = null;
            _language = _language == "id" ? "en" : "id";
            Application.Current!.RequestedThemeVariant = ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
            _sample = sample; _values = [];
            Build();
            await Run(0);
            await Task.Delay(sample.Id is "lane-change" or "line-balancing" ? 900 : 250);
            if (_failure is null && _stage?.Problem is not { }) continue;
            failures++;
            Console.Error.WriteLine($"{sample.Id}: {_failure?.ToString() ?? _stage?.Problem}");
        }
        Console.WriteLine($"{_catalog.All.Count} samples, {failures} failures");
        (Application.Current!.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)!.Shutdown(failures);
    }
}
