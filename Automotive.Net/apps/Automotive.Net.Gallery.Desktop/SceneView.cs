using Automotive.Net.Adapters.Three;
using Automotive.Net.Visualization;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using ThreeNet;
using ThreeNet.Avalonia;

namespace Automotive.Net.Gallery.Desktop;

/// <summary>3D stage with orbit camera and playback controls.</summary>
public sealed class SceneView : Panel
{
    private readonly ThreeNetView _view;
    private readonly Slider _seek = new() { Minimum = 0, Maximum = 1, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _clock = new() { VerticalAlignment = VerticalAlignment.Center, MinWidth = 92, TextAlignment = TextAlignment.Right };
    private readonly Button _play = new() { MinWidth = 78 };
    private readonly Border _bar;
    private readonly TextBlock _problem = new() { IsVisible = false, TextWrapping = TextWrapping.Wrap, Margin = new(24), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly Func<string, string, string> _t;
    private ThreeSceneBinding? _binding;
    private SceneModel? _next, _shown;
    private bool _keepCamera, _playing = true, _writing;
    private float _yaw, _pitch, _distance;
    private double _time;
    private Avalonia.Point? _drag;

    public SceneView(Func<string, string, string> t)
    {
        _t = t;
        Height = 460;
        _view = new ThreeNetView { RendererOptions = RendererOptions.Default with { BgraOutput = true, VSync = false, MsaaSamples = 4, Shadows = true } };
        _view.Frame += OnFrame;
        _view.RenderFailed += (_, message) =>
        {
            _problem.Text = t($"The 3D view could not start: {message}. Update the graphics driver. The numbers and charts below still work.", $"Tampilan 3D tidak dapat dijalankan: {message}. Perbarui driver grafis. Angka dan grafik di bawah tetap berfungsi.");
            _problem.IsVisible = true;
        };
        _view.PointerPressed += (_, e) => { _drag = e.GetPosition(_view); e.Pointer.Capture(_view); };
        _view.PointerReleased += (_, e) => { _drag = null; e.Pointer.Capture(null); };
        _view.PointerMoved += (_, e) =>
        {
            if (_drag is not { } from) return;
            var to = e.GetPosition(_view);
            _yaw -= (float)(to.X - from.X) * 0.4f;
            _pitch = Math.Clamp(_pitch + (float)(to.Y - from.Y) * 0.3f, 2, 88);
            _drag = to;
        };
        // Plain wheel movement scrolls the page; Ctrl zooms the scene.
        _view.PointerWheelChanged += (_, e) =>
        {
            if (!e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Control)) return;
            _distance *= MathF.Pow(0.88f, (float)e.Delta.Y);
            e.Handled = true;
        };
        _play.Click += (_, _) => { if (_binding is { } b && _time >= b.Model.Duration) _time = 0; _playing = !_playing; Label(); };
        _seek.ValueChanged += (_, e) => { if (_writing || _binding is null) return; _time = e.NewValue * _binding.Model.Duration; _playing = false; Label(); };
        var row = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(_play, Dock.Left); DockPanel.SetDock(_clock, Dock.Right);
        _seek.Margin = new(14, 0);
        row.Children.AddRange([_play, _clock, _seek]);
        _bar = new Border { Child = row, Padding = new(12, 4), VerticalAlignment = VerticalAlignment.Bottom, IsVisible = false };
        _bar.Bind(Border.BackgroundProperty, this.GetResourceObservable("Surface"));
        var reset = new Button { Content = t("Reset view", "Atur ulang tampilan"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(12) };
        reset.Click += (_, _) => Home();
        ToolTip.SetTip(_view, t("Drag to turn. Hold Ctrl and scroll to zoom.", "Seret untuk memutar. Ctrl dan roda mouse untuk memperbesar."));
        Children.AddRange([_view, _bar, reset, _problem]);
        ActualThemeVariantChanged += (_, _) => { if (_shown is not null) { _next = _shown; _keepCamera = true; } };
        Label();
    }

    /// <summary>Why the 3D view does not work, if it does not.</summary>
    public string? Problem => _problem.IsVisible ? _problem.Text : null;

    private bool Dark => ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;

    /// <summary>Shows a scene. The change happens between frames, where ThreeNet allows it.</summary>
    public void Show(SceneModel model)
    {
        _keepCamera = _binding is not null;
        _next = model;
        if (_binding is null) Swap();
    }

    private void Swap()
    {
        if (_next is not { } model) return;
        _next = null;
        _shown = model;
        var old = _binding;
        _binding = new ThreeSceneBinding(Themed(model), Dark ? 0x22302Du : 0xCFD8D6u, Dark ? 0.75f : 1);
        _bar.IsVisible = model.Duration > 0;
        if (_keepCamera) _time = Math.Min(_time, model.Duration); else { _time = 0; Home(); }
        _view.Scene = _binding.Scene;
        _view.Camera = _binding.Camera;
        Apply();
        // The view may still hold the previous scene for the frame in progress.
        if (old is not null) Avalonia.Threading.Dispatcher.UIThread.Post(old.Scene.Dispose, Avalonia.Threading.DispatcherPriority.Background);
    }

    /// <summary>The ground follows the window theme; everything else keeps its real colour.</summary>
    private SceneModel Themed(SceneModel model)
    {
        if (!Dark) return model;
        static uint Dim(uint c, float f) => (uint)((c >> 16 & 255) * f) << 16 | (uint)((c >> 8 & 255) * f) << 8 | (uint)((c & 255) * f);
        static SceneNode Painted(SceneNode n, uint color) => new(n.Name) { Shape = n.Shape, Material = n.Material! with { Color = color }, Position = n.Position, Rotation = n.Rotation, Track = n.Track, Children = n.Children };
        return model with
        {
            Nodes = [.. model.Nodes.Select(n => n is { Name: "floor" or "ground", Material: not null } ? Painted(n, 0x2B3A37) : n is { Name: "road", Material: { } road } ? Painted(n, Dim(road.Color, 0.6f)) : n)],
        };
    }

    private void Home()
    {
        if (_binding is not { } b) return;
        (_yaw, _pitch, _distance) = (b.Model.Camera.YawDegrees, b.Model.Camera.PitchDegrees, b.Model.Camera.Distance);
    }

    private void Label() => _play.Content = _playing ? _t("Pause", "Jeda") : _t("Play", "Putar");

    private void Apply()
    {
        _binding!.Update(Math.Min(_time, _binding.Model.Duration));
        _binding.PlaceCamera(_yaw, _pitch, _distance);
    }

    private void OnFrame(object? sender, FrameEventArgs e)
    {
        if (_next is not null) { Avalonia.Threading.Dispatcher.UIThread.Post(Swap); return; }
        if (_binding is not { } b) return;
        double duration = b.Model.Duration;
        if (duration > 0)
        {
            if (_playing) _time += Math.Min(e.DeltaSeconds, 0.1);
            if (_time > duration + 0.8) _time = 0;
            _writing = true;
            _seek.Value = Math.Min(1, _time / duration);
            _writing = false;
            _clock.Text = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Math.Min(_time, duration):0.0} / {duration:0.0} s");
        }
        Apply();
    }

    /// <summary>Jumps to a time and stops, for screenshots.</summary>
    internal void Freeze(double share) { _time = (_binding?.Model.Duration ?? 0) * share; _playing = false; Label(); }
}
