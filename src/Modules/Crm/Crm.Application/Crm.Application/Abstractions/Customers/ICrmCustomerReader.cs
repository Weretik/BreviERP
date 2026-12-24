using Crm.Domain.Quotes.ValueObjects;

namespace Crm.Application.Abstractions.Customers;

/// <summary>
/// Clients of «Контрагенти» that a КП, a manager task or an embroidery calculation links to; an adapter reads them
/// through Counterparties.Contracts (CP-001).
/// </summary>
public interface ICrmCustomerReader
{
    /// <summary>The active, not merged client with this public id; null when there is none.</summary>
    Task<CrmCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>
    /// The public ids a record of this client card may carry (CARD-001 R-04): the client and the clients merged into it.
    /// Just the given id when there is no such card.
    /// </summary>
    Task<IReadOnlyList<Guid>> FindLinkedPublicIdsAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>The one active client each company name means; a name of no card or of several is left out.</summary>
    Task<IReadOnlyDictionary<string, CrmCustomer>> FindActiveByNamesAsync(IReadOnlyCollection<string> names,
        CancellationToken cancellationToken);

    /// <summary>Active, not merged clients by KeepinCRM client id, for the transfer of old КП (R-25).</summary>
    Task<IReadOnlyDictionary<string, QuoteCustomer>> FindActiveByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
        CancellationToken cancellationToken);
}
