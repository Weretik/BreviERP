using Correspondence.Domain.Mailboxes;

namespace Correspondence.Domain.Letters.Parts;

/// <summary>The letter in one mailbox, a part of <see cref="Letter"/> (MAIL-001 D3).</summary>
public sealed class LetterCopy
{
    public const int GmailIdMaxLength = 50;

    private LetterCopy()
    {
        GmailId = string.Empty;
    }

    internal LetterCopy(MailboxId mailboxId, string gmailId, bool isSource)
    {
        MailboxId = mailboxId;
        GmailId = gmailId;
        IsSource = isSource;
    }

    public MailboxId MailboxId { get; private set; }
    public string GmailId { get; private set; }

    /// <summary>The letter's texts and part numbers come from this copy.</summary>
    public bool IsSource { get; private set; }

    internal void SetSource(bool isSource) => IsSource = isSource;
}
