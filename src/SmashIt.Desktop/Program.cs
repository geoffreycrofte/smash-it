using Avalonia;
using SmashIt.Core.Shell;

namespace SmashIt.Desktop;

/// <summary>Entry point of the macOS and Linux app.</summary>
public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        L10n.Use(AppSettings.Current.Language);
        // Another window is open: it takes these files.
        using var instance = PrimaryInstance.TryBecomePrimary(AppSettings.Folder, args);
        if (instance is null) return 0;
        App.Instance = instance;
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>Also used by Avalonia's XAML previewer.</summary>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
