namespace Deals.Application.Abstractions.Counterparties;

/// <summary>
/// The client a deal made or changed in Brevi picks (DEAL-002 D2): an active, not merged client of «Контрагенти ›
/// Клієнти»; null when there is none.
/// </summary>
public interface IDealCustomerLookup
{
    Task<DealCustomerMatch?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>
    /// What a deal of this client card may carry (CARD-001 R-04): the public ids of the client and of the clients merged
    /// into it, and their names for a deal moved from KeepinCRM without a client in Brevi. Null when there is no card.
    /// </summary>
    Task<DealCustomerLink?> FindLinkAsync(Guid publicId, CancellationToken cancellationToken);
}

public sealed record DealCustomerLink(IReadOnlyList<Guid> PublicIds, IReadOnlyList<string> Names);

/// <summary>A client of «Клієнти»: its public id and current name.</summary>
public sealed record DealCustomerMatch(Guid PublicId, string Name);
