using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

namespace SmashIt.Desktop;

/// <summary>Release notes as controls (<see cref="ReleaseNotesText"/> reads their Markdown).</summary>
internal static class ReleaseNotesView
{
    private static readonly FontFamily CodeFont = new("Menlo, DejaVu Sans Mono, Liberation Mono, Consolas, monospace");

    public static Control Render(string markdown)
    {
        var panel = new StackPanel { Spacing = 4 };
        foreach (var block in ReleaseNotesText.Parse(markdown)) panel.Children.Add(Render(block));
        return panel;
    }

    private static Control Render(NoteBlock block)
    {
        var text = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };
        foreach (var span in block.Spans) text.Inlines!.Add(Render(span));
        switch (block.Kind)
        {
            case NoteBlockKind.Heading:
                text.FontWeight = FontWeight.SemiBold;
                text.Margin = new Thickness(0, 8, 0, 0);
                return text;
            case NoteBlockKind.Bullet:
                // The text wraps under itself, not under the bullet.
                var item = new DockPanel { Margin = new Thickness(4 + 16 * block.Depth, 0, 0, 0) };
                var bullet = new TextBlock { Text = "•", Width = 14 };
                DockPanel.SetDock(bullet, Dock.Left);
                item.Children.Add(bullet);
                item.Children.Add(text);
                return item;
            default:
                return text;
        }
    }

    private static Inline Render(NoteSpan span) => span.Kind switch
    {
        NoteSpanKind.Bold => new Run(span.Text) { FontWeight = FontWeight.SemiBold },
        NoteSpanKind.Code => new Run(span.Text) { FontFamily = CodeFont },
        // A control, for the keyboard and screen readers.
        NoteSpanKind.Link => new InlineUIContainer(new HyperlinkButton
        {
            NavigateUri = span.Url,
            Padding = default,
            VerticalAlignment = VerticalAlignment.Bottom,
            Content = new TextBlock { Text = span.Text, TextDecorations = TextDecorations.Underline },
        })
        {
            BaselineAlignment = BaselineAlignment.TextBottom,
        },
        _ => new Run(span.Text),
    };
}
