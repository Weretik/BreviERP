namespace Deals.Application.Abstractions.Counterparties;

/// <summary>
/// The client a deal made or changed in Brevi picks (DEAL-002 D2): an active, not merged client of «Контрагенти ›
/// Клієнти»; null when there is none.
/// </summary>
public interface IDealCustomerLookup
{
    Task<DealCustomerMatch?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken);
}

/// <summary>A client of «Клієнти»: its public id and current name.</summary>
public sealed record DealCustomerMatch(Guid PublicId, string Name);
