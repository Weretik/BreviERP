namespace Correspondence.Application.Abstractions;

/// <summary>Mailboxes for commands, tracked; never saves on its own.</summary>
public interface IMailboxRepository
{
    Task<Mailbox?> FindByAddressAsync(EmailAddress address, CancellationToken cancellationToken);

    /// <summary>The mailbox this person has connected now, or null.</summary>
    Task<Mailbox?> FindConnectedAsync(UserId owner, CancellationToken cancellationToken);

    /// <summary>The connected mailbox that waited longest for reading, except <paramref name="skip"/>; or null.</summary>
    Task<Mailbox?> NextToReadAsync(IReadOnlyCollection<MailboxId> skip, CancellationToken cancellationToken);

    /// <summary>The addresses of every mailbox Brevi knows, connected or not.</summary>
    Task<IReadOnlySet<string>> ListAddressesAsync(CancellationToken cancellationToken);

    void Add(Mailbox mailbox);
}
