using BuildingBlocks.Domain.Events;

namespace Correspondence.Domain.Mailboxes.Events;

/// <summary>A person connected or disconnected their mailbox (MAIL-001 R-10); saved to «Журнал дій» with the change.</summary>
public sealed record MailboxRecorded(MailboxId MailboxId, MailboxChange Kind, string OwnerName) : IDomainEvent;
