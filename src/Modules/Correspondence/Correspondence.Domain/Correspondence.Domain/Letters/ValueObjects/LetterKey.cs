using System.Security.Cryptography;
using System.Text;

namespace Correspondence.Domain.Letters.ValueObjects;

/// <summary>
/// What makes a letter one letter in every mailbox: its RFC 5322 <c>Message-ID</c>, a hash of a very long one, or the
/// mailbox and Gmail id when the letter has none (MAIL-001 D3, R-01).
/// </summary>
public readonly record struct LetterKey(string Value)
{
    public const int MaxLength = 300;

    public static LetterKey Of(string? messageId, Guid mailbox, string gmailId)
    {
        var text = LetterText.Clean(messageId).Trim('<', '>', ' ');
        if (text.Length == 0) return new LetterKey($"gmail:{mailbox:N}:{gmailId}");
        return new LetterKey(text.Length <= MaxLength
            ? text
            : "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
    }

    public override string ToString() => Value;
}
