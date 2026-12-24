using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Customers;
using Crm.Domain.Quotes.ValueObjects;

namespace IntegrationTests.Crm.Support;

/// <summary>
/// «Контрагенти» as Crm sees them in these tests (CP-001): clients live in another module, so a test adds the ones it
/// links to here instead of saving them in the crm schema.
/// </summary>
public sealed class FakeCrmCustomers : ICrmCustomerReader
{
    private readonly Dictionary<Guid, CrmCustomer> _byPublicId = [];
    private readonly Dictionary<string, QuoteCustomer> _byKeepinId = new(StringComparer.Ordinal);
    private long _nextId = 1;

    /// <summary>Adds an active client and returns its public id.</summary>
    public Guid Add(string name, string? keepinId = null)
    {
        var ids = new QuoteCustomer(new CustomerId(_nextId++), Guid.NewGuid());
        _byPublicId[ids.PublicId] = new CrmCustomer(ids, name);
        if (keepinId is not null) _byKeepinId[keepinId] = ids;
        return ids.PublicId;
    }

    public Task<CrmCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(_byPublicId.GetValueOrDefault(publicId));

    /// <summary>Clients merged into a card, by the card's public id.</summary>
    public Dictionary<Guid, Guid[]> Merged { get; } = [];

    public Task<IReadOnlyList<Guid>> FindLinkedPublicIdsAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>([publicId, .. Merged.GetValueOrDefault(publicId, [])]);

    public Task<IReadOnlyDictionary<string, CrmCustomer>> FindActiveByNamesAsync(IReadOnlyCollection<string> names,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, CrmCustomer>>(names.Distinct(StringComparer.Ordinal)
            .Select(name => (name, found: _byPublicId.Values.Where(x => x.Name == name).Take(2).ToList()))
            .Where(x => x.found.Count == 1)
            .ToDictionary(x => x.name, x => x.found[0], StringComparer.Ordinal));

    public Task<IReadOnlyDictionary<string, QuoteCustomer>> FindActiveByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, QuoteCustomer>>(keepinIds.Where(_byKeepinId.ContainsKey).Distinct()
            .ToDictionary(x => x, x => _byKeepinId[x], StringComparer.Ordinal));
}
