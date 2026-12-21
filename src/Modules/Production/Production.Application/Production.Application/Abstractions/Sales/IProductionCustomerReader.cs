namespace Production.Application.Abstractions.Sales;

/// <summary>Clients of Crm by public id; orders keep the internal id they copied from the КП (CARD-001 R-04).</summary>
public interface IProductionCustomerReader
{
    /// <returns>The internal id, or null when there is no such client.</returns>
    Task<long?> FindInternalIdAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>
    /// What an order of this client card may carry: the internal ids of the client and of the clients merged into it,
    /// their names and the numbers of their КП. An order moved from the old «Цех» has no client id, only a
    /// name and a КП number (CARD-001 R-04). Null when there is no such card.
    /// </summary>
    Task<ProductionCustomerLink?> FindLinkAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>The active, not merged client card a new order picks (таблиця п.63); null otherwise.</summary>
    Task<ProductionCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken);
}

/// <summary>A client card: the internal id an order stores, its public id and its current name.</summary>
public sealed record ProductionCustomer(long Id, Guid PublicId, string Name);

public sealed record ProductionCustomerLink(
    IReadOnlyList<long> CustomerIds,
    IReadOnlyList<string> Names,
    IReadOnlyList<string> QuoteNumbers);
