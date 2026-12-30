using System.Text;
using MimeKit;

namespace Correspondence.Infrastructure.Integrations.Gmail.Letters;

/// <summary>The text of a letter: its plain text, or its HTML turned into text (MAIL-001 D4).</summary>
internal static class LetterBody
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

    static LetterBody() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static string Of(GmailPart part)
    {
        if (part.IsFile) return string.Empty;
        if (part.Is("text/plain")) return Text(part);
        if (part.Is("text/html")) return HtmlText.Of(Text(part));
        var texts = part.Parts ?? [];
        if (!part.Is("multipart/alternative"))
            return string.Join("\n\n", texts.Select(Of).Where(x => !string.IsNullOrWhiteSpace(x)));

        // The same text in several forms, simplest first; some programs leave the plain form empty.
        return texts.Select(Of).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? string.Empty;
    }

    /// <summary>The bytes of a part; Gmail sends them in base64url.</summary>
    public static byte[] Bytes(string? data)
    {
        var text = (data ?? string.Empty).Replace('-', '+').Replace('_', '/').TrimEnd('=');
        return Convert.FromBase64String(text.PadRight(text.Length + (4 - text.Length % 4) % 4, '='));
    }

    /// <summary>Gmail turns most texts into UTF-8; one that is not is read by the charset it names.</summary>
    private static string Text(GmailPart part)
    {
        var bytes = Bytes(part.Body?.Data);
        try
        {
            return StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Charset(part.Header("Content-Type")).GetString(bytes);
        }
    }

    private static Encoding Charset(string contentType)
    {
        try
        {
            return ContentType.TryParse(contentType, out var type) && !string.IsNullOrEmpty(type.Charset)
                ? Encoding.GetEncoding(type.Charset)
                : Encoding.UTF8;
        }
        catch (ArgumentException)
        {
            return Encoding.UTF8;
        }
    }
}
