using Deals.Application.Abstractions.Counterparties;

namespace Deals.Application.Features.Deals.Queries.Shared;

/// <summary>
/// The deals of a client card (CARD-001 R-04): of the client and of clients merged into it, and KeepinCRM deals whose
/// client was not in Brevi yet but has the card's name now. «Угоди» and «Взаєморозрахунки» match a client the same way.
/// </summary>
internal static class DealCustomerFilter
{
    public static async Task<IQueryable<Deal>> OfAsync(IQueryable<Deal> rows, IDealCustomerLookup customers,
        Guid customerId, CancellationToken cancellationToken)
    {
        var link = await customers.FindLinkAsync(customerId, cancellationToken);
        var ids = (link?.PublicIds ?? [customerId]).Select(x => (Guid?)x).ToList();
        var names = (link?.Names ?? []).ToList();
        return rows.Where(x => ids.Contains(x.CustomerPublicId)
                               || (x.CustomerPublicId == null && x.CustomerName != null
                                   && names.Contains(x.CustomerName.Trim())));
    }
}
