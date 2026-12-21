using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerLinkKeys;

/// <summary>
/// The client and the clients merged into it, level by level: a survivor merged again keeps its own victims. A few
/// small reads at most, since a merge chain is short.
/// </summary>
public sealed class GetCustomerLinkKeysHandler(ICustomerReadRepository repository)
    : IQueryHandler<GetCustomerLinkKeysQuery, CustomerLinkKeysRow?>
{
    private const int MaxDepth = 5;

    public async ValueTask<CustomerLinkKeysRow?> Handle(GetCustomerLinkKeysQuery query,
        CancellationToken cancellationToken)
    {
        var root = await repository.FirstOrDefaultAsync(new CustomerLinkKeySpec(query.PublicId), cancellationToken);
        if (root is null) return null;

        var found = new List<CustomerLinkKey> { root };
        var level = new List<CustomerId> { new(root.Id) };
        for (var depth = 0; depth < MaxDepth && level.Count > 0; depth++)
        {
            var merged = await repository.ListAsync(new MergedCustomerLinkKeysSpec(level), cancellationToken);
            var fresh = merged.Where(x => found.All(f => f.Id != x.Id)).ToList();
            found.AddRange(fresh);
            level = fresh.Select(x => new CustomerId(x.Id)).ToList();
        }

        var names = found.Select(x => x.Name).Concat(await OwnNamesAsync(found, cancellationToken));
        return new CustomerLinkKeysRow(found.Select(x => x.Id).ToArray(), found.Select(x => x.PublicId).ToArray(),
            names.Distinct(StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// The card's legal entities and alternative names (CP-004 R-04). A name another card has too is left out: a record
    /// with that name only must not be shown as this client's.
    /// </summary>
    private async Task<IEnumerable<string>> OwnNamesAsync(List<CustomerLinkKey> found, CancellationToken cancellationToken)
    {
        var ids = found.Select(x => new CustomerId(x.Id)).ToList();
        var names = (await repository.ListAsync(new CustomerOtherNamesSpec(ids), cancellationToken))
            .SelectMany(x => x.LegalEntities.Concat(x.Aliases)).ToList();
        if (names.Count == 0) return [];
        var keys = names.Select(CustomerText.Normalize).Distinct().ToList();
        var others = await repository.ListAsync(new CustomersWithNamesSpec(keys, ids), cancellationToken);
        var taken = others.SelectMany(x => x.LegalEntities.Concat(x.Aliases).Append(x.DisplayName))
            .Select(CustomerText.Normalize).ToHashSet();
        return names.Where(x => !taken.Contains(CustomerText.Normalize(x)));
    }
}
