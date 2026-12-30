using System.Globalization;
using System.Net;
using System.Text;
using Correspondence.Domain.Letters.Enums;
using Correspondence.Domain.Letters.ValueObjects;
using MimeKit;
using MimeKit.Utils;

namespace Correspondence.Infrastructure.Integrations.Gmail.Letters;

/// <summary>
/// A Gmail message as the facts of a letter (MAIL-001 R-01, ADR-0014): time of receipt, participants, texts and the
/// list of files. Throws <see cref="FormatException"/> when the message has no id or time.
/// </summary>
internal static class GmailLetterParser
{
    public static LetterFacts Parse(GmailMessage message)
    {
        if (string.IsNullOrEmpty(message.Id) || message.Payload is not { } payload) throw new FormatException("немає вмісту");
        if (!long.TryParse(message.InternalDate, CultureInfo.InvariantCulture, out var milliseconds) || milliseconds <= 0)
            throw new FormatException("немає дати");

        return new LetterFacts(message.Id, payload.Header("Message-ID"),
            DateTimeOffset.FromUnixTimeMilliseconds(milliseconds), message.LabelIds?.Contains("SENT") == true,
            Decode(payload.Header("Subject")), WebUtility.HtmlDecode(message.Snippet), LetterBody.Of(payload),
            [
                .. People(payload, "From", ParticipantRole.From), .. People(payload, "To", ParticipantRole.To),
                .. People(payload, "Cc", ParticipantRole.Cc), .. People(payload, "Bcc", ParticipantRole.Bcc)
            ],
            payload.All().Where(x => x.IsFile && !string.IsNullOrEmpty(x.PartId)).Select(File).ToArray());
    }

    /// <summary>The name of a file, or of a letter attached whole.</summary>
    public static string FileName(GmailPart part) =>
        string.IsNullOrEmpty(part.FileName) ? "лист.eml" : Decode(part.FileName);

    private static AttachmentFacts File(GmailPart part)
    {
        var disposition = part.Header("Content-Disposition");
        var isPicture = part.MimeType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true;
        var isInline = isPicture && (disposition.StartsWith("inline", StringComparison.OrdinalIgnoreCase)
            || (part.Header("Content-ID").Length > 0
                && !disposition.StartsWith("attachment", StringComparison.OrdinalIgnoreCase)));
        return new AttachmentFacts(part.PartId!, FileName(part), part.MimeType, part.Body?.Size ?? 0, isInline);
    }

    /// <summary>Addresses of a header, also inside groups; an unreadable header gives none.</summary>
    private static IEnumerable<ParticipantFacts> People(GmailPart payload, string header, ParticipantRole role)
    {
        var text = payload.Header(header);
        return text.Length > 0 && InternetAddressList.TryParse(text, out var list)
            ? list.Mailboxes.Select(x => new ParticipantFacts(role, x.Address, x.Name))
            : [];
    }

    private static string Decode(string text) => Rfc2047.DecodeText(Encoding.UTF8.GetBytes(text));
}
