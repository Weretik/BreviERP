namespace Correspondence.Domain.Mailboxes.Events;

/// <summary>What a person did to their mailbox, for «Журнал дій».</summary>
public enum MailboxChange
{
    Connected = 1,
    Disconnected = 2
}
