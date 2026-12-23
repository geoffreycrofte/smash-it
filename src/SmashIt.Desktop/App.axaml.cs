using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using SmashIt.Presentation.ViewModels;

namespace SmashIt.Desktop;

public sealed class App : Application
{
    private MainViewModel? _viewModel;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _viewModel = new MainViewModel(new AvaloniaDesktop());
            var window = new MainWindow(_viewModel);
            desktop.MainWindow = window;
            // The before/after windows close with the main one, which owns their temporary files.
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            _viewModel.LanguageChanged += () => RebuildMainWindow(desktop);
            _viewModel.Updates.ExitRequested += () => desktop.Shutdown();

            // Files passed on the command line ("Open with Smash It") are processed right away.
            if (desktop.Args is { Length: > 0 } paths)
                Dispatcher.UIThread.Post(() => _ = _viewModel.AddPathsAsync(paths));
            Dispatcher.UIThread.Post(() => _ = _viewModel.Updates.StartupAsync());
        }
        base.OnFrameworkInitializationCompleted();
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
