using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using SmashIt.Presentation.ViewModels;

namespace SmashIt.Desktop;

/// <summary>
/// Before/after comparison, as in the Windows app: both images stacked, the "before" one clipped left of a split line
/// that the user drags (the mouse anywhere, or the arrow keys).
/// </summary>
public sealed partial class PreviewWindow : Window
{
    /// <summary>Between a badge and the edge of the image, or the divider: closer to the divider, the badge hides.</summary>
    private const double BadgeMargin = 12;

    private readonly CancellationTokenSource _closed = new();
    private Bitmap? _before;
    private Bitmap? _after;
    private bool _dragging;

    /// <summary>For Avalonia's XAML loader and previewer only.</summary>
    public PreviewWindow() => InitializeComponent();

    public PreviewWindow(FileItem item, string beforePath, string afterPath) : this()
    {
        Title = $"{Strings.PreviewTitle} — {item.Name}";
        FileNameText.Text = Path.GetFileName(afterPath);
        SizesText.Text = $"{item.OriginalSizeText} → {item.FinalSizeText}   ({item.GainText})";
        BeforeBadgeText.Text = $"{Strings.Before} · {item.OriginalSizeText}";
        AfterBadgeText.Text = $"{Strings.After} · {item.FinalSizeText}";

        Stage.PointerPressed += OnStagePointerPressed;
        Stage.PointerMoved += (_, e) => { if (_dragging) SplitAtPointer(e); };
        Stage.PointerReleased += (_, e) => { _dragging = false; e.Pointer.Capture(null); };
        Stage.PointerCaptureLost += (_, _) => _dragging = false;
        Stage.DoubleTapped += (_, _) => Handle.Value = 50;
        // The stage's size, the zoom and the scrolling all end in a layout pass or a scroll: the overlay follows.
        Stage.SizeChanged += (_, _) => FitImages();
        ImageHost.SizeChanged += (_, _) => UpdateSplit();
        Scroller.ScrollChanged += (_, _) => UpdateSplit();
        ScalingChanged += (_, _) => FitImages(); // another screen: 100 % stays one image pixel per screen pixel
        KeyDown += OnWindowKeyDown;
        Closed += (_, _) =>
        {
            _closed.Cancel();
            BeforeImage.Source = AfterImage.Source = null;
            _before?.Dispose();
            _after?.Dispose();
        };
        _ = LoadAsync(beforePath, afterPath);
    }

    private async Task LoadAsync(string beforePath, string afterPath)
    {
        try
        {
            var before = ImageLoader.LoadAsync(beforePath, _closed.Token);
            var after = ImageLoader.LoadAsync(afterPath, _closed.Token);
            await Task.WhenAll(before, after);
            (_before, _after) = (before.Result, after.Result);
            if (_closed.IsCancellationRequested)
            {
                _before.Dispose();
                _after.Dispose();
                return;
            }

            // Both are drawn in the box of the compressed one: "before" is stretched onto it when it was resized.
            BeforeImage.Source = _before;
            AfterImage.Source = _after;
            LoadingPanel.IsVisible = false;
            Overlay.IsVisible = true;
            Stage.Cursor = new Cursor(StandardCursorType.SizeWestEast);
            ActualSizeButton.IsEnabled = true;
            FitImages();
            Handle.Focus(NavigationMethod.Tab); // with its focus ring: the arrow keys work from here
        }
        catch (OperationCanceledException)
        {
            // The window was closed while loading.
        }
        catch (Exception ex)
        {
            LoadingBar.IsVisible = false;
            StatusText.Text = Strings.PreviewFailed(ex.Message);
        }
    }

    /// <summary>
    /// Sizes the images: fitted (shrunk to the stage, never enlarged, nothing scrolls), or 100 % (one image pixel per
    /// screen pixel, scrollable).
    /// </summary>
    private void FitImages()
    {
        if (_after is not { } after) return;
        var pixels = after.PixelSize;
        double scale;
        if (ActualSizeButton.IsChecked == true) scale = 1 / RenderScaling;
        else
        {
            var margin = ImageHost.Margin;
            scale = Math.Min(1, Math.Min(
                (Stage.Bounds.Width - margin.Left - margin.Right) / pixels.Width,
                (Stage.Bounds.Height - margin.Top - margin.Bottom) / pixels.Height));
        }
        ImageHost.Width = Math.Max(1, pixels.Width * scale);
        ImageHost.Height = Math.Max(1, pixels.Height * scale);
        UpdateSplit();
    }

    private void OnActualSizeToggled(object? sender, RoutedEventArgs e)
    {
        var actual = ActualSizeButton.IsChecked == true;
        Scroller.HorizontalScrollBarVisibility = Scroller.VerticalScrollBarVisibility =
            actual ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        FitImages();
        UpdateLayout();
        // Look where the divider is, half way down: that's where the difference is being compared.
        Scroller.Offset = actual
            ? new Vector(
                Math.Max(0, ImageHost.Margin.Left + Handle.Value / 100 * ImageHost.Width - Scroller.Viewport.Width / 2),
                Math.Max(0, ImageHost.Margin.Top + ImageHost.Height / 2 - Scroller.Viewport.Height / 2))
            : default;
        UpdateSplit();
    }

    private void OnSplitChanged(object? sender, RangeBaseValueChangedEventArgs e) => UpdateSplit();

    /// <summary>Clips "before" at the divider, and places the line, the handle and the badges over the images.</summary>
    private void UpdateSplit()
    {
        if (_after is null || ImageHost.TranslatePoint(default, Stage) is not { } origin) return;
        var size = ImageHost.Bounds.Size;
        if (size.Width <= 0 || size.Height <= 0) return;

        var split = Handle.Value / 100 * size.Width;
        BeforeImage.Clip = new RectangleGeometry(new Rect(0, 0, split, size.Height));

        // At 100 % the images are larger than the stage: the overlay stays on the part in view.
        var view = new Rect(origin, size).Intersect(new Rect(Stage.Bounds.Size));
        if (view.Width <= 0 || view.Height <= 0) return;

        var x = origin.X + split;
        SplitLine.Opacity = Handle.Opacity = x >= view.Left - 1 && x <= view.Right + 1 ? 1 : 0;
        SplitLine.Height = view.Height;
        Place(SplitLine, x - SplitLine.Width / 2, view.Top);
        Place(Handle, Math.Clamp(x, view.Left, view.Right) - Handle.Width / 2, view.Center.Y - Handle.Height / 2);

        BeforeBadge.Measure(Size.Infinity);
        Place(BeforeBadge, view.Left + BadgeMargin, view.Top + BadgeMargin);
        BeforeBadge.Opacity = x - view.Left >= BeforeBadge.DesiredSize.Width + 2 * BadgeMargin ? 1 : 0;
        AfterBadge.Measure(Size.Infinity);
        Place(AfterBadge, view.Right - AfterBadge.DesiredSize.Width - BadgeMargin, view.Top + BadgeMargin);
        AfterBadge.Opacity = view.Right - x >= AfterBadge.DesiredSize.Width + 2 * BadgeMargin ? 1 : 0;
    }

    private static void Place(Control control, double left, double top)
    {
        Canvas.SetLeft(control, left);
        Canvas.SetTop(control, top);
    }

    private void OnStagePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // A press on a scrollbar scrolls; it doesn't move the divider.
        if (_after is null || (e.Source as Visual)?.FindAncestorOfType<ScrollBar>(includeSelf: true) is not null) return;
        if (!e.GetCurrentPoint(Stage).Properties.IsLeftButtonPressed) return;
        _dragging = true;
        e.Pointer.Capture(Stage);
        SplitAtPointer(e);
        Handle.Focus(NavigationMethod.Pointer);
    }

    private void SplitAtPointer(PointerEventArgs e)
    {
        if (ImageHost.Bounds.Width > 0) Handle.Value = e.GetPosition(ImageHost).X / ImageHost.Bounds.Width * 100;
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.KeyModifiers != KeyModifiers.None) return;
        if (e.Key == Key.Escape) Close();
        else if (e.Key == Key.Z && ActualSizeButton.IsEnabled) ActualSizeButton.IsChecked = ActualSizeButton.IsChecked != true;
        else return;
        e.Handled = true;
    }
}
