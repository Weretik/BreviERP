using Correspondence.Application.Features.Letters.Shared.Cards;

namespace Correspondence.Application.Features.Letters.Shared;

/// <summary>The unsorted letters of one person and whose their addresses are.</summary>
public sealed record OwnLettersScope(IQueryable<Letter> Letters, CardIndex Cards);

/// <summary>
/// «Нерозібрані листи» (MAIL-001 R-08): letters of the person's own mailboxes that no card or more than one card can
/// have. Also the only way to open such a letter, so nobody opens somebody else's.
/// </summary>
public sealed class OwnLetters(ICorrespondenceDbContext db, CardResolver resolver)
{
    /// <summary>Letters of this person's mailboxes with a counterpart, whatever card they are in.</summary>
    public IQueryable<Letter> Of(UserId owner) => db.Letters.AsNoTracking()
        .Where(x => x.Copies.Any(c => db.Mailboxes.Any(m => m.Id == c.MailboxId && m.OwnerId == owner))
                    && x.Addresses.Any(a => a.IsCounterpart));

    public async Task<OwnLettersScope> UnsortedAsync(UserId owner, CancellationToken cancellationToken)
    {
        var rows = Of(owner).Where(x => x.Placement == LetterPlacement.ByAddress);
        var addresses = await rows.SelectMany(x => x.Addresses).Where(a => a.IsCounterpart).Select(a => a.Address)
            .Distinct().ToListAsync(cancellationToken);
        var index = await resolver.ResolveAsync(addresses, cancellationToken);
        var known = index.Known.ToList();
        var shared = index.Shared.ToList();
        var several = await OfSeveralCardsAsync(rows, known, index, cancellationToken);

        return new OwnLettersScope(rows.Where(x => !x.Addresses.Any(a => a.IsCounterpart && known.Contains(a.Address))
            || x.Addresses.Any(a => a.IsCounterpart && shared.Contains(a.Address))
            || several.Contains(x.Id)), index);
    }

    /// <summary>Letters with two or more known counterparts of different cards; there are few of them.</summary>
    private static async Task<List<LetterId>> OfSeveralCardsAsync(IQueryable<Letter> rows, List<string> known,
        CardIndex index, CancellationToken cancellationToken)
    {
        if (known.Count < 2) return [];
        var pairs = await rows.Where(x => x.Addresses.Count(a => a.IsCounterpart && known.Contains(a.Address)) > 1)
            .SelectMany(x => x.Addresses.Where(a => a.IsCounterpart && known.Contains(a.Address)),
                (letter, address) => new { letter.Id, address.Address })
            .ToListAsync(cancellationToken);
        return pairs.GroupBy(x => x.Id)
            .Where(x => x.SelectMany(pair => index.Of(pair.Address)).Distinct().Skip(1).Any())
            .Select(x => x.Key).ToList();
    }
}
