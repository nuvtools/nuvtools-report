using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace NuvTools.Report.Documents;

/// <summary>
/// Rich text (HTML from an editor) as plain paragraphs, for documents that print text and not markup:
/// block elements become paragraphs, line breaks stay, list items get a bullet, tags and scripts go and
/// entities are decoded.
/// </summary>
public static partial class HtmlText
{
    /// <summary>The paragraphs of the HTML, without empty ones; none for empty input.</summary>
    public static IReadOnlyList<string> ToParagraphs(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return [];

        var text = DroppedElements().Replace(html, string.Empty);
        text = LineBreak().Replace(text, "\n");
        text = ListItem().Replace(text, "\n\n• ");
        text = BlockEnd().Replace(text, "\n\n");
        text = Tag().Replace(text, string.Empty);
        text = WebUtility.HtmlDecode(text).Replace(' ', ' ');

        var paragraphs = new List<string>();

        foreach (var block in text.Replace("\r\n", "\n").Split("\n\n"))
        {
            var lines = block.Split('\n')
                .Select(line => Spaces().Replace(line, " ").Trim())
                .Where(line => line.Length > 0);

            var paragraph = string.Join('\n', lines);
            if (paragraph.Length > 0) paragraphs.Add(paragraph);
        }

        return paragraphs;
    }

    /// <summary>The HTML as one text, paragraphs separated by a blank line.</summary>
    public static string ToPlainText(string? html)
    {
        var builder = new StringBuilder();

        foreach (var paragraph in ToParagraphs(html))
        {
            if (builder.Length > 0) builder.Append("\n\n");
            builder.Append(paragraph);
        }

        return builder.ToString();
    }

    [GeneratedRegex(@"<(script|style|head)\b[^>]*>.*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex DroppedElements();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreak();

    [GeneratedRegex(@"<li\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ListItem();

    [GeneratedRegex(@"</(p|div|h[1-6]|li|ul|ol|tr|table|blockquote|section|article)\s*>|<(p|div|h[1-6]|ul|ol|tr|table|blockquote|hr)\b[^>]*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockEnd();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"[ \t\f\v]+")]
    private static partial Regex Spaces();
}
