using BuildingBlocks.Domain.Identifiers.People;
using Correspondence.Application.Abstractions;
using Correspondence.Domain.Letters.ValueObjects;
using Correspondence.Domain.Mailboxes;
using Microsoft.EntityFrameworkCore;

namespace Correspondence.Infrastructure.Persistence.Repositories;

/// <summary>Mailboxes for commands, tracked; the handler saves.</summary>
internal sealed class MailboxRepository(CorrespondenceDbContext db) : IMailboxRepository
{
    public Task<Mailbox?> FindByAddressAsync(EmailAddress address, CancellationToken cancellationToken)
    {
        var text = address.Value;
        return db.Mailboxes.SingleOrDefaultAsync(x => x.Address == text, cancellationToken);
    }

    public Task<Mailbox?> FindConnectedAsync(UserId owner, CancellationToken cancellationToken) =>
        db.Mailboxes.SingleOrDefaultAsync(x => x.OwnerId == owner && x.ProtectedRefreshToken != null, cancellationToken);

    public Task<Mailbox?> NextToReadAsync(IReadOnlyCollection<MailboxId> skip, CancellationToken cancellationToken)
    {
        var done = skip.ToList();
        return db.Mailboxes.Where(x => x.ProtectedRefreshToken != null && !x.NeedsReconnect && !done.Contains(x.Id))
            .OrderBy(x => x.LastRunAt != null).ThenBy(x => x.LastRunAt).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<string>> ListAddressesAsync(CancellationToken cancellationToken) =>
        (await db.Mailboxes.AsNoTracking().Select(x => x.Address).ToListAsync(cancellationToken))
        .ToHashSet(StringComparer.Ordinal);

    public void Add(Mailbox mailbox) => db.Mailboxes.Add(mailbox);
}
