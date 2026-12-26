using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using SmashIt.Core.Shell;
using SmashIt.Presentation.ViewModels;

namespace SmashIt.Desktop;

public sealed class App : Application
{
    /// <summary>A file manager starts the app once per selected file: they are gathered until the launches stop.</summary>
    private static readonly TimeSpan GatherDelay = TimeSpan.FromMilliseconds(400);

    private readonly List<string> _incoming = [];
    private MainViewModel? _viewModel;
    private DispatcherTimer? _gather;

    /// <summary>Set by <see cref="Program"/>: later launches come through it.</summary>
    internal static PrimaryInstance? Instance { get; set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) Start(desktop);
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>"async void": an error here must stop the app, not leave it running without a window.</summary>
    private async void Start(IClassicDesktopStyleApplicationLifetime desktop)
    {
        // The before/after windows close with the main one, which owns their temporary files.
        desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
        var splash = SplashWindow.TryShow();

        var viewModel = _viewModel = new MainViewModel(new AvaloniaDesktop());
        var window = new MainWindow(viewModel);
        SetApplicationMenu();
        viewModel.LanguageChanged += () =>
        {
            RebuildMainWindow(desktop);
            SetApplicationMenu();
        };
        viewModel.Updates.ExitRequested += () => desktop.Shutdown();

        // The main window shows up when the splash leaves, not behind it.
        if (splash is not null) await splash.MinimumAsync();
        desktop.MainWindow = window;
        window.Show();

        // One batch (and one question) for all the files that arrive together.
        _gather = new DispatcherTimer(GatherDelay, DispatcherPriority.Normal, OnGathered);
        _gather.Stop();
        // Files passed on the command line are processed right away; later launches land in this window.
        Receive(desktop.Args ?? []);
        Instance?.OnLaunchForwarded(paths => Dispatcher.UIThread.Post(() =>
        {
            Receive(paths);
            (desktop.MainWindow as MainWindow)?.BringToFront();
        }));

        if (splash is not null) await splash.FadeOutAsync();
        await viewModel.Updates.StartupAsync();
    }

    private void Receive(string[] paths)
    {
        if (paths.Length == 0) return;
        _incoming.AddRange(paths);
        _gather?.Stop();
        _gather?.Start();
    }

    private void OnGathered(object? sender, EventArgs e)
    {
        _gather?.Stop();
        var batch = _incoming.ToArray();
        _incoming.Clear();
        if (batch.Length > 0) _ = _viewModel?.AddPathsAsync(batch);
    }

    /// <summary>
    /// macOS: the "Smash It" menu, with Settings and its usual shortcut above the entries the system adds (without it,
    /// Avalonia puts its own "About Avalonia" there).
    /// </summary>
    private void SetApplicationMenu()
    {
        if (!OperatingSystem.IsMacOS() || _viewModel is not { } viewModel) return;
        var settings = new NativeMenuItem(Strings.Settings + "…") { Gesture = new KeyGesture(Key.OemComma, KeyModifiers.Meta) };
        settings.Click += (_, _) => viewModel.IsSettingsOpen = !viewModel.IsSettingsOpen;
        NativeMenu.SetMenu(this, new NativeMenu { settings });
    }

    /// <summary>The texts are read when a window is built: a new language means a new window, same files and settings.</summary>
    private void RebuildMainWindow(IClassicDesktopStyleApplicationLifetime desktop)
    {
        if (desktop.MainWindow is not MainWindow old || _viewModel is null) return;
        var replacement = new MainWindow(_viewModel);
        desktop.MainWindow = replacement;
        replacement.Show();
        old.CloseForReplacement();
    }
}
