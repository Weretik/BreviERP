namespace Counterparties.Application.Features.Customers.Queries.GetCustomerLinkKeys;

/// <summary>
/// What other modules may have stored for a client card (CARD-001 R-04): the client itself and every client merged
/// into it, by internal id, public id and name. Records made before a merge, or moved from an old system with the
/// client's name only, belong to the card too. Null when there is no such client or it was merged into another.
/// </summary>
public sealed record GetCustomerLinkKeysQuery(Guid PublicId) : IQuery<CustomerLinkKeysRow?>;

/// <param name="InternalIds">The client first, then the clients merged into it.</param>
/// <param name="Names">Trimmed names (as written) of the same clients.</param>
public sealed record CustomerLinkKeysRow(
    IReadOnlyList<long> InternalIds,
    IReadOnlyList<Guid> PublicIds,
    IReadOnlyList<string> Names);
