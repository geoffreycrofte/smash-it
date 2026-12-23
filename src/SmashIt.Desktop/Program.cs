using Avalonia;

namespace SmashIt.Desktop;

/// <summary>Entry point of the macOS and Linux app.</summary>
public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        L10n.Use(AppSettings.Current.Language);
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>Also used by Avalonia's XAML previewer.</summary>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
