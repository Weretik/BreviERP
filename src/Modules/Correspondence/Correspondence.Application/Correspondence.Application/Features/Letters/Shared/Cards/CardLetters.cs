using Correspondence.Application.Abstractions.Cards;

namespace Correspondence.Application.Features.Letters.Shared.Cards;

/// <summary>The letters of one card as a query, and whether the card has any address to find letters by.</summary>
public sealed record CardLettersScope(IQueryable<Letter> Letters, bool HasAddresses);

/// <summary>
/// The letters of a client or lead card (MAIL-001 R-04–R-07): those whose counterparts belong to this card and no
/// other, and those attached to it by hand. The list, one letter and its files all go through this scope, so nothing
/// opens that the list would not show. Null when there is no such card for this reader.
/// </summary>
public sealed class CardLetters(ICorrespondenceDbContext db, ICustomerCards customers, ILeadCards leads,
    CardResolver resolver)
{
    public async Task<CardLettersScope?> FindAsync(CardTarget target, CardReader reader,
        CancellationToken cancellationToken)
    {
        if (target.CustomerId is { } customerId) return await OfCustomerAsync(customerId, reader, cancellationToken);
        return target.LeadId is { } leadId ? await OfLeadAsync(new LeadId(leadId), cancellationToken) : null;
    }

    private async Task<CardLettersScope?> OfCustomerAsync(Guid publicId, CardReader reader,
        CancellationToken cancellationToken)
    {
        var customer = await customers.FindAsync(publicId, reader, cancellationToken);
        if (customer is null) return null;
        var own = await leads.FindOfCustomerAsync(customer, cancellationToken);
        var emails = customer.Emails.Concat(own.SelectMany(x => x.Emails)).Distinct(StringComparer.Ordinal).ToArray();
        return await ScopeAsync(CardRef.Customer(publicId), emails, customer.Ids, own.Select(x => x.Id).ToArray(),
            cancellationToken);
    }

    private async Task<CardLettersScope?> OfLeadAsync(LeadId id, CancellationToken cancellationToken)
    {
        var lead = await leads.FindAsync(id, cancellationToken);
        if (lead is null) return null;
        return await ScopeAsync(await resolver.CardOfAsync(lead, cancellationToken), lead.Emails, [], [id],
            cancellationToken);
    }

    private async Task<CardLettersScope> ScopeAsync(CardRef card, IReadOnlyList<string> emails,
        IReadOnlyList<CustomerId> customerIds, IReadOnlyList<LeadId> leadIds, CancellationToken cancellationToken)
    {
        var customerKeys = customerIds.Select(x => (CustomerId?)x).ToList();
        var leadKeys = leadIds.Select(x => (LeadId?)x).ToList();
        var rows = db.Letters.AsNoTracking();
        if (emails.Count == 0)
            return new CardLettersScope(rows.Where(x => x.Placement == LetterPlacement.Attached
                && (customerKeys.Contains(x.AttachedCustomerId) || leadKeys.Contains(x.AttachedLeadId))), false);

        // Everyone the card's addresses wrote with: a letter that also belongs to another card is nobody's yet.
        var together = await rows.Where(x => x.Placement == LetterPlacement.ByAddress
                && x.Addresses.Any(a => a.IsCounterpart && emails.Contains(a.Address)))
            .SelectMany(x => x.Addresses).Where(a => a.IsCounterpart).Select(a => a.Address)
            .Distinct().ToListAsync(cancellationToken);
        var index = await resolver.ResolveAsync(together.Union(emails).ToArray(), cancellationToken);
        var ours = emails.Where(x => index.IsOnly(x, card)).ToList();
        var foreign = index.Known.Where(x => !index.IsOnly(x, card)).ToList();

        return new CardLettersScope(rows.Where(x =>
            (x.Placement == LetterPlacement.ByAddress
             && x.Addresses.Any(a => a.IsCounterpart && ours.Contains(a.Address))
             && !x.Addresses.Any(a => a.IsCounterpart && foreign.Contains(a.Address)))
            || (x.Placement == LetterPlacement.Attached
                && (customerKeys.Contains(x.AttachedCustomerId) || leadKeys.Contains(x.AttachedLeadId)))), true);
    }
}
