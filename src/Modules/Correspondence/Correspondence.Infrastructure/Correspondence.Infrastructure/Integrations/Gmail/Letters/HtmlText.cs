using System.Text;
using System.Text.RegularExpressions;
using MimeKit.Text;

namespace Correspondence.Infrastructure.Integrations.Gmail.Letters;

/// <summary>
/// The readable text of an HTML letter: paragraphs and table rows on their own lines, a link with its address, no
/// markup, style, script or picture.
/// </summary>
internal static partial class HtmlText
{
    private static readonly HashSet<HtmlTagId> Hidden =
        [HtmlTagId.Head, HtmlTagId.Style, HtmlTagId.Script, HtmlTagId.Title, HtmlTagId.NoScript];

    private static readonly HashSet<HtmlTagId> Blocks =
    [
        HtmlTagId.P, HtmlTagId.Div, HtmlTagId.TR, HtmlTagId.LI, HtmlTagId.UL, HtmlTagId.OL, HtmlTagId.Table,
        HtmlTagId.BlockQuote, HtmlTagId.H1, HtmlTagId.H2, HtmlTagId.H3, HtmlTagId.H4, HtmlTagId.H5, HtmlTagId.H6,
        HtmlTagId.HR, HtmlTagId.Pre
    ];

    public static string Of(string html)
    {
        var tokenizer = new HtmlTokenizer(new StringReader(html));
        var text = new StringBuilder();
        HtmlTagId? hidden = null;
        string? link = null;
        var linkStart = 0;
        while (tokenizer.ReadNextToken(out var token))
        {
            if (token is HtmlTagToken tag)
            {
                if (hidden is not null)
                {
                    if (tag.IsEndTag && tag.Id == hidden) hidden = null;
                    continue;
                }

                if (Hidden.Contains(tag.Id) && tag is { IsEndTag: false, IsEmptyElement: false }) hidden = tag.Id;
                else if (tag.Id == HtmlTagId.Br || Blocks.Contains(tag.Id)) text.Append('\n');
                else if (tag.Id == HtmlTagId.TD && tag.IsEndTag) text.Append("  ");
                else if (tag.Id == HtmlTagId.A)
                {
                    if (tag.IsEndTag) AppendLink(text, link, linkStart);
                    link = tag.IsEndTag ? null : Address(tag);
                    linkStart = text.Length;
                }
            }
            else if (token is HtmlDataToken data && hidden is null && token.Kind == HtmlTokenKind.Data)
            {
                text.Append(LineBreaks().Replace(data.Data, " "));
            }
        }

        return Tidy(text.ToString());
    }

    private static string? Address(HtmlTagToken tag) =>
        tag.Attributes.FirstOrDefault(x => x.Id == HtmlAttributeId.Href)?.Value?.Trim() is { } href
        && Uri.TryCreate(href, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? tag.Attributes.First(x => x.Id == HtmlAttributeId.Href).Value!.Trim()
            : null;

    /// <summary>Adds the address of a link whose text does not say it; a picture with a link adds nothing.</summary>
    private static void AppendLink(StringBuilder text, string? link, int start)
    {
        if (link is null) return;
        var shown = text.ToString(start, text.Length - start).Trim();
        if (shown.Length > 0 && !link.Contains(shown, StringComparison.OrdinalIgnoreCase)) text.Append($" ({link})");
    }

    private static string Tidy(string text)
    {
        var lines = text.Replace('\u00A0', ' ').Split('\n').Select(x => Spaces().Replace(x, " ").Trim());
        return EmptyLines().Replace(string.Join('\n', lines), "\n\n").Trim();
    }

    [GeneratedRegex(@"[\r\n\t]+")]
    private static partial Regex LineBreaks();

    [GeneratedRegex(@"[ \t\u200B]{2,}")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex EmptyLines();
}
