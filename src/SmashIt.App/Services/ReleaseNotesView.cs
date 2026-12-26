using System.Globalization;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using SmashIt.Core.Updates;

namespace SmashIt.App.Services;

/// <summary>Shows GitHub release notes (<see cref="ReleaseNotesText"/> reads their Markdown).</summary>
public static class ReleaseNotesView
{
    public static UIElement Build(IReadOnlyList<ReleaseInfo> releases)
    {
        var panel = new StackPanel { Spacing = 20 };
        var culture = CultureInfo.GetCultureInfo(L10n.IsFrench ? "fr-FR" : "en-US");
        foreach (var release in releases)
        {
            var section = new StackPanel { Spacing = 6 };
            var heading = release.PublishedAt is { } date
                ? $"{release.Title} · {date.ToLocalTime().ToString("d MMMM yyyy", culture)}"
                : release.Title;
            section.Children.Add(new TextBlock
            {
                Text = heading,
                Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"],
                TextWrapping = TextWrapping.Wrap,
            });
            section.Children.Add(Render(release.Notes));
            panel.Children.Add(section);
        }
        return new ScrollViewer { Content = panel, MaxHeight = 440, Padding = new Thickness(0, 0, 12, 0) };
    }

    private static RichTextBlock Render(string markdown)
    {
        var text = new RichTextBlock { TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true };
        foreach (var block in ReleaseNotesText.Parse(markdown))
        {
            var paragraph = new Paragraph
            {
                Margin = block.Kind switch
                {
                    NoteBlockKind.Heading => new Thickness(0, 8, 0, 2),
                    NoteBlockKind.Bullet => new Thickness(4 + 16 * block.Depth, 2, 0, 2),
                    _ => new Thickness(0, 2, 0, 2),
                },
            };
            if (block.Kind == NoteBlockKind.Heading) paragraph.FontWeight = FontWeights.SemiBold;
            if (block.Kind == NoteBlockKind.Bullet) paragraph.Inlines.Add(new Run { Text = "•  " });
            foreach (var span in block.Spans) paragraph.Inlines.Add(Render(span));
            text.Blocks.Add(paragraph);
        }
        return text;
    }

    private static Inline Render(NoteSpan span)
    {
        var run = new Run { Text = span.Text };
        switch (span.Kind)
        {
            case NoteSpanKind.Bold:
                run.FontWeight = FontWeights.SemiBold;
                return run;
            case NoteSpanKind.Code:
                run.FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Consolas");
                return run;
            case NoteSpanKind.Link:
                var link = new Hyperlink { NavigateUri = span.Url };
                link.Inlines.Add(run);
                return link;
            default:
                return run;
        }
    }
}
