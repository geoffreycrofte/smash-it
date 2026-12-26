using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SmashIt.Desktop;

/// <summary>
/// Startup splash, as in the Windows app: the mascot floating on a transparent background while the main window is
/// prepared. Without transparency (a Linux desktop with no compositor) it stays invisible rather than show a box.
/// </summary>
internal sealed class SplashWindow : Window
{
    private const double ImageHeight = 300;
    private const int FadeSteps = 12;

    /// <summary>How long it stays up at least, counted from when it appeared.</summary>
    private static readonly TimeSpan Minimum = TimeSpan.FromMilliseconds(1200);

    private readonly Stopwatch _shown = new();

    public SplashWindow()
    {
        Title = $"Smash It – {Strings.Loading}";
        WindowDecorations = WindowDecorations.None;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        CanResize = false;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        IsHitTestVisible = false;
        using var image = AssetLoader.Open(new Uri("avares://SmashIt.Desktop/Assets/SmashIt-splash.png"));
        var mascot = new Image { Source = new Bitmap(image), Height = ImageHeight, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapInterpolationMode(mascot, BitmapInterpolationMode.HighQuality);
        AutomationProperties.SetAccessibilityView(mascot, AccessibilityView.Raw);
        Content = mascot;
    }

    /// <summary>Shows it; <c>null</c> if anything goes wrong (no splash, no crash).</summary>
    public static SplashWindow? TryShow()
    {
        SplashWindow? splash = null;
        try
        {
            splash = new SplashWindow();
            splash.Show();
            if (splash.ActualTransparencyLevel == WindowTransparencyLevel.Transparent)
            {
                splash._shown.Start();
                return splash;
            }
        }
        catch (Exception)
        {
            // Decoration only.
        }
        splash?.Close();
        return null;
    }

    /// <summary>Waits until it has been seen for long enough.</summary>
    public Task MinimumAsync()
    {
        var left = Minimum - _shown.Elapsed;
        return left > TimeSpan.Zero ? Task.Delay(left) : Task.CompletedTask;
    }

    /// <summary>Fades it out, then closes it.</summary>
    public async Task FadeOutAsync()
    {
        for (var step = FadeSteps - 1; step > 0; step--)
        {
            Opacity = (double)step / FadeSteps;
            await Task.Delay(16);
        }
        Close();
    }
}
