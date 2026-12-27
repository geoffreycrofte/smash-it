using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using SmashIt.Core.Updates;
using SmashIt.Presentation.ViewModels;

namespace SmashIt.Desktop;

public sealed partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _replaced;

    /// <summary>For Avalonia's XAML loader and previewer only.</summary>
    public MainWindow() : this(new MainViewModel(new AvaloniaDesktop())) { }

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        viewModel.AskWhereToSave = AskWhereToSaveAsync;
        viewModel.Updates.ShowNotes = ShowReleaseNotesAsync;

        Root.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        Root.AddHandler(DragDrop.DropEvent, OnDrop);
        // Before the list, which keeps Enter for its selection.
        FileList.AddHandler(KeyDownEvent, OnFileListKeyDown, RoutingStrategies.Tunnel);

        PreviewCache.Clean(includeCurrent: false);
        Closed += (_, _) =>
        {
            // The preview copies belong to the files in the list: kept when the window is only rebuilt.
            if (_replaced) return;
            viewModel.FlushSettings();
            AppSettings.Current.Save();
            PreviewCache.Clean(includeCurrent: true);
        };
    }

    /// <summary>Closes this window after a new one took its place (language change).</summary>
    public void CloseForReplacement()
    {
        _replaced = true;
        Close();
    }

    /// <summary>A later launch gave its files to this window.</summary>
    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    private static void OnDragOver(object? sender, DragEventArgs e) =>
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (e.DataTransfer.TryGetFiles() is not { } items) return;
        await _viewModel.AddPathsAsync(LocalPaths(items));
    }

    private async void OnAddFilesClick(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Strings.AddFiles,
            AllowMultiple = true,
        });
        await _viewModel.AddPathsAsync(LocalPaths(files));
    }

    private void OnPreviewClick(object? sender, RoutedEventArgs e) => OpenPreview(sender);

    private void OnFileDoubleTapped(object? sender, TappedEventArgs e) => OpenPreview(e.Source);

    /// <summary>Enter on a row opens its before/after view, like a double-click.</summary>
    private void OnFileListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && OpenPreview(e.Source)) e.Handled = true;
    }

    /// <summary>Opens the before/after view of the row <paramref name="source"/> is in, if it has one.</summary>
    private static bool OpenPreview(object? source)
    {
        var row = (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);
        if (row?.DataContext is not FileItem { CanPreview: true } item) return false;
        new PreviewWindow(item, item.PreviewOriginalPath!, item.Result!.OutputPath!).Show();
        return true;
    }

    /// <summary>The mascot only shows when the whole invitation fits under it.</summary>
    private void OnEmptyAreaSizeChanged(object? sender, SizeChangedEventArgs e) =>
        Hero.IsVisible = e.NewSize is { Width: >= 420, Height: >= 500 };

    private void OnCloseBannerClick(object? sender, RoutedEventArgs e) => _viewModel.Updates.IsBannerOpen = false;

    private static IEnumerable<string> LocalPaths(IEnumerable<IStorageItem> items) =>
        items.Select(item => item.TryGetLocalPath()).OfType<string>();

    /// <summary>"Where should the compressed files go?", preset to the last choice.</summary>
    private async Task<OutputLocationAnswer?> AskWhereToSaveAsync(IReadOnlyList<string> files)
    {
        Activate();
        var dialog = new WhereToSaveDialog(files.Count, _viewModel.OutputLocationIndex == 1, _viewModel.CopyAlreadyOptimal);
        return await dialog.ShowDialog<OutputLocationAnswer?>(this);
    }

    /// <summary>The notes of one or more releases, newest first.</summary>
    private async Task ShowReleaseNotesAsync(string title, IReadOnlyList<ReleaseInfo> releases) =>
        await new ReleaseNotesDialog(title, releases).ShowDialog(this);
}
