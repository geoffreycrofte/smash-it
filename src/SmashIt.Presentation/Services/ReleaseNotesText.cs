using System.Text.RegularExpressions;
using SmashIt.Core.Updates;

namespace SmashIt.Presentation.Services;

public enum NoteBlockKind { Paragraph, Heading, Bullet }

/// <summary>A paragraph, heading or list item. <paramref name="Depth"/>: how deep a list item is nested, from 0.</summary>
public sealed record NoteBlock(NoteBlockKind Kind, int Depth, IReadOnlyList<NoteSpan> Spans);

public enum NoteSpanKind { Text, Bold, Code, Link }

/// <summary>A piece of a block's text; <paramref name="Url"/> only for a link.</summary>
public sealed record NoteSpan(NoteSpanKind Kind, string Text, Uri? Url = null);

/// <summary>
/// Reads GitHub release notes for the apps to show. They are Markdown; only what release notes use is recognized
/// (headings, lists, bold, code, links), the rest stays as plain text.
/// </summary>
public static partial class ReleaseNotesText
{
    public static IReadOnlyList<NoteBlock> Parse(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return [new(NoteBlockKind.Paragraph, 0, [new(NoteSpanKind.Text, L10n.T("No notes for this version.", "Pas de notes pour cette version."))])];

        var blocks = new List<NoteBlock>();
        // Wrapped list items and paragraphs come back as one line each.
        foreach (var line in Changelog.LogicalLines(markdown))
        {
            if (line.Trim() is "---" or "***") continue;
            if (line.StartsWith("<!--", StringComparison.Ordinal)) continue;

            if (Heading().Match(line) is { Success: true } heading)
                blocks.Add(new(NoteBlockKind.Heading, 0, [new(NoteSpanKind.Text, heading.Groups[2].Value)]));
            else if (Bullet().Match(line) is { Success: true } bullet)
                blocks.Add(new(NoteBlockKind.Bullet, bullet.Groups[1].Value.Length / 2, Spans(bullet.Groups[2].Value)));
            else
                blocks.Add(new(NoteBlockKind.Paragraph, 0, Spans(line.Trim())));
        }
        return blocks;
    }

    /// <summary>**bold**, `code`, [text](url) and bare links; everything else as typed.</summary>
    private static List<NoteSpan> Spans(string line)
    {
        var spans = new List<NoteSpan>();
        var position = 0;
        foreach (Match match in Inline().Matches(line))
        {
            if (match.Index > position) spans.Add(new(NoteSpanKind.Text, line[position..match.Index]));
            if (match.Groups["bold"].Success)
                spans.Add(new(NoteSpanKind.Bold, match.Groups["bold"].Value));
            else if (match.Groups["code"].Success)
                spans.Add(new(NoteSpanKind.Code, match.Groups["code"].Value));
            else if (match.Groups["label"].Success)
                spans.Add(Link(match.Groups["label"].Value, match.Groups["url"].Value));
            else
                spans.Add(Link(ShortUrl(match.Groups["bare"].Value), match.Groups["bare"].Value));
            position = match.Index + match.Length;
        }
        if (position < line.Length) spans.Add(new(NoteSpanKind.Text, line[position..]));
        return spans;
    }

    /// <summary>Web links only: anything else (a file, another app's scheme) stays text.</summary>
    private static NoteSpan Link(string label, string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is ("https" or "http")
            ? new(NoteSpanKind.Link, label, uri)
            : new(NoteSpanKind.Text, label);

    /// <summary>".../pull/42" reads as "#42", like on GitHub.</summary>
    private static string ShortUrl(string url) =>
        PullOrIssue().Match(url) is { Success: true } m ? "#" + m.Groups[1].Value : url;

    [GeneratedRegex(@"^(#{1,6})\s+(.+)$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^(\s*)(?:[-*+]|\d+\.)\s+(.+)$")]
    private static partial Regex Bullet();

    [GeneratedRegex(@"\*\*(?<bold>.+?)\*\*|`(?<code>[^`]+)`|\[(?<label>[^\]]+)\]\((?<url>[^)\s]+)\)|(?<bare>https?://[^\s)]+)")]
    private static partial Regex Inline();

    [GeneratedRegex(@"/(?:pull|issues)/(\d+)$")]
    private static partial Regex PullOrIssue();
}
