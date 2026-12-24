using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Automotive.Net.Gallery.Desktop;

/// <summary>Command line: <c>--sample id</c>, <c>--lang en|id</c>, <c>--theme light|dark</c>, <c>--screenshot file.png</c> (renders and exits), <c>--check</c> (opens every sample and exits with the number of failures).</summary>
public sealed record StartOptions(string? Sample, string Language, string? Theme, string? Screenshot, bool Check = false)
{
    public static StartOptions Parse(string[] args)
    {
        string? Value(string name) => Array.IndexOf(args, name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : null;
        string system = Environment.GetEnvironmentVariable("AUTOMOTIVE_LANG") ?? "en";
        return new(Value("--sample"), (Value("--lang") ?? system) == "id" ? "id" : "en", Value("--theme"), Value("--screenshot"), args.Contains("--check"));
    }
}

public sealed class App : Application
{
    public static StartOptions Options { get; set; } = new(null, "en", null, null);

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (Options.Theme is { } theme) RequestedThemeVariant = theme == "dark" ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) desktop.MainWindow = new MainWindow(Options);
        base.OnFrameworkInitializationCompleted();
    }
}

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        App.Options = StartOptions.Parse(args);
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
