namespace Correspondence.Domain.Mailboxes;

/// <summary>Identity of <see cref="Mailbox"/>; a version 7 GUID made by the code.</summary>
public readonly record struct MailboxId(Guid Value)
{
    public static MailboxId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
