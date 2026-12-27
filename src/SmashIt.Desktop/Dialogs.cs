using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using SmashIt.Core.Updates;
using SmashIt.Presentation.ViewModels;

namespace SmashIt.Desktop;

/// <summary>A small modal window: content, then its buttons at the bottom right. Escape closes it.</summary>
public abstract class DialogWindow : Window
{
    protected DialogWindow(string title)
    {
        Title = title;
        SizeToContent = SizeToContent.Height;
        Width = 480;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            Close();
            e.Handled = true;
        };
    }

    protected void SetContent(Control body, params Button[] buttons)
    {
        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        foreach (var button in buttons) footer.Children.Add(button);
        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 20,
            Children =
            {
                new StackPanel
                {
                    Spacing = 4,
                    Children =
                    {
                        new TextBlock { Text = Title, Classes = { "title" } },
                        new Avalonia.Controls.Shapes.Path { Classes = { "stroke" } },
                    },
                },
                body,
                footer,
            },
        };
    }
}

/// <summary>"Where should the compressed files go?", asked when several files arrive at once.</summary>
public sealed class WhereToSaveDialog : DialogWindow
{
    /// <summary>For Avalonia's XAML tooling only.</summary>
    public WhereToSaveDialog() : this(2, false, false) { }

    public WhereToSaveDialog(int count, bool inCompressedFolder, bool copyAlreadyOptimal) : base(Strings.WhereTitle)
    {
        var nextTo = new RadioButton { GroupName = "where", Content = Strings.NextToOriginals, IsChecked = !inCompressedFolder };
        var folder = new RadioButton { GroupName = "where", Content = Strings.InCompressedFolder, IsChecked = inCompressedFolder };
        // Only meaningful with the folder: shown under that choice, preset to the last answer.
        var copyAll = new CheckBox
        {
            Content = new TextBlock { Text = Strings.CopyAlreadyOptimal, TextWrapping = TextWrapping.Wrap },
            IsChecked = copyAlreadyOptimal,
            Margin = new Thickness(28, 0, 0, 0),
            IsVisible = inCompressedFolder,
        };
        folder.IsCheckedChanged += (_, _) => copyAll.IsVisible = folder.IsChecked == true;
        var dontAsk = new CheckBox { Content = Strings.DontAskAgain };

        var compress = new Button { Content = Strings.CompressButton, IsDefault = true, Classes = { "accent" } };
        compress.Click += (_, _) => Close(new OutputLocationAnswer(folder.IsChecked == true, copyAll.IsChecked == true, dontAsk.IsChecked == true));
        var cancel = new Button { Content = Strings.Cancel, IsCancel = true };
        cancel.Click += (_, _) => Close(null);

        SetContent(
            new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = Strings.WhereIntro(count), TextWrapping = TextWrapping.Wrap },
                    nextTo, folder, copyAll, dontAsk,
                },
            },
            compress, cancel);
        Opened += (_, _) => (folder.IsChecked == true ? folder : nextTo).Focus();
    }
}

/// <summary>Release notes, newest first.</summary>
public sealed class ReleaseNotesDialog : DialogWindow
{
    /// <summary>For Avalonia's XAML tooling only.</summary>
    public ReleaseNotesDialog() : this(string.Empty, []) { }

    public ReleaseNotesDialog(string title, IReadOnlyList<ReleaseInfo> releases) : base(title)
    {
        Width = 600;
        var culture = CultureInfo.GetCultureInfo(L10n.IsFrench ? "fr-FR" : "en-US");
        var notes = new StackPanel { Spacing = 20 };
        foreach (var release in releases)
        {
            var heading = release.PublishedAt is { } date
                ? $"{release.Title} · {date.ToLocalTime().ToString("d MMMM yyyy", culture)}"
                : release.Title;
            notes.Children.Add(new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = heading, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
                    ReleaseNotesView.Render(release.Notes),
                },
            });
        }

        var close = new Button { Content = Strings.Close, IsDefault = true, IsCancel = true };
        close.Click += (_, _) => Close();
        SetContent(new ScrollViewer { Content = notes, MaxHeight = 440, Padding = new Thickness(0, 0, 12, 0) }, close);
    }
}
