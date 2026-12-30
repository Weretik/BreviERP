using BuildingBlocks.Domain.Identifiers.People;
using Correspondence.Application.Abstractions;
using Correspondence.Domain.Letters;
using Correspondence.Domain.Letters.ValueObjects;
using Correspondence.Domain.Mailboxes;
using Microsoft.EntityFrameworkCore;

namespace Correspondence.Infrastructure.Persistence.Repositories;

/// <summary>Letters for commands, tracked with their parts; the handler saves.</summary>
internal sealed class LetterRepository(CorrespondenceDbContext db) : ILetterRepository
{
    public async Task<IReadOnlyList<Letter>> ListByKeysAsync(IReadOnlyCollection<LetterKey> keys,
        CancellationToken cancellationToken)
    {
        var wanted = keys.ToList();
        return await db.Letters.Where(x => wanted.Contains(x.Key)).AsSplitQuery().ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Letter>> ListOwnAsync(UserId owner, IReadOnlyCollection<LetterId> ids,
        CancellationToken cancellationToken)
    {
        var wanted = ids.ToList();
        return await db.Letters.Where(x => wanted.Contains(x.Id)
                && x.Copies.Any(c => db.Mailboxes.Any(m => m.Id == c.MailboxId && m.OwnerId == owner)))
            .AsSplitQuery().ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<string>> FindKnownGmailIdsAsync(MailboxId mailbox,
        IReadOnlyCollection<string> gmailIds, CancellationToken cancellationToken)
    {
        var wanted = gmailIds.ToList();
        return (await db.Letters.AsNoTracking().SelectMany(x => x.Copies)
            .Where(x => x.MailboxId == mailbox && wanted.Contains(x.GmailId)).Select(x => x.GmailId)
            .ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
    }

    public void Add(Letter letter) => db.Letters.Add(letter);
}
