using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Contracts.Customers;
using Crm.Application.Abstractions.Customers;
using Crm.Domain.Quotes.ValueObjects;

namespace Crm.Infrastructure.Adapters.Counterparties;

/// <summary>Clients for КП, tasks and embroidery through Counterparties.Contracts (CP-001).</summary>
internal sealed class CrmCustomerReader(ICustomerDirectory customers) : ICrmCustomerReader
{
    public async Task<CrmCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindActiveAsync(publicId, cancellationToken) is { } customer
            ? new CrmCustomer(Ids(customer), customer.DisplayName)
            : null;

    public async Task<IReadOnlyList<Guid>> FindLinkedPublicIdsAsync(Guid publicId, CancellationToken cancellationToken) =>
        (await customers.FindLinkKeysAsync(publicId, cancellationToken))?.PublicIds ?? [publicId];

    public async Task<IReadOnlyDictionary<string, CrmCustomer>> FindActiveByNamesAsync(IReadOnlyCollection<string> names,
        CancellationToken cancellationToken) =>
        (await customers.FindActiveByNamesAsync(names, cancellationToken))
        .ToDictionary(x => x.Key, x => new CrmCustomer(Ids(x.Value), x.Value.DisplayName), StringComparer.Ordinal);

    /// <summary>
    /// The transfer of old КП may name more clients than one Counterparties lookup takes (5000 ids), as it could before
    /// CP-001: the ids go in chunks of <see cref="ChunkSize"/>, one query per chunk, not one per id.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, QuoteCustomer>> FindActiveByKeepinIdsAsync(
        IReadOnlyCollection<string> keepinIds, CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, QuoteCustomer>();
        foreach (var chunk in keepinIds.Distinct(StringComparer.Ordinal).Chunk(ChunkSize))
            foreach (var (keepinId, customer) in await customers.FindActiveByKeepinIdsAsync(chunk, cancellationToken))
                found[keepinId] = Ids(customer);
        return found;
    }

    /// <summary>The most ids one Counterparties lookup by KeepinCRM id takes (its validator).</summary>
    public const int ChunkSize = 5000;

    private static QuoteCustomer Ids(CustomerRef customer) => new(new CustomerId(customer.Id), customer.PublicId);
}
