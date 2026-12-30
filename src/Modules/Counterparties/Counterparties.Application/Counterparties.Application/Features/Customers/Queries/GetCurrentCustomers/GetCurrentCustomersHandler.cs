using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCurrentCustomers;

/// <summary>Follows merges level by level: one small read per level, and a merge chain is short.</summary>
public sealed class GetCurrentCustomersHandler(ICustomerReadRepository repository)
    : IQueryHandler<GetCurrentCustomersQuery, IReadOnlyDictionary<Guid, CurrentCustomerRow>>
{
    private const int MaxDepth = 5;

    public async ValueTask<IReadOnlyDictionary<Guid, CurrentCustomerRow>> Handle(GetCurrentCustomersQuery query,
        CancellationToken cancellationToken)
    {
        var asked = await repository.ListAsync(new MergeLinksByPublicIdSpec(query.PublicIds.Distinct().ToList()),
            cancellationToken);
        var known = asked.ToDictionary(x => x.Id);
        for (var depth = 0; depth < MaxDepth; depth++)
        {
            var next = Survivors(known.Values).Where(x => !known.ContainsKey(x)).Distinct().ToList();
            if (next.Count == 0) break;
            foreach (var link in await repository.ListAsync(new MergeLinksByIdSpec(next), cancellationToken))
                known[link.Id] = link;
        }

        return asked.ToDictionary(x => x.PublicId, x => Row(Current(x, known)));
    }

    private static CurrentCustomerRow Row(CustomerMergeLink link) => new(link.PublicId, link.Name, link.Active);

    private static IEnumerable<CustomerId> Survivors(IEnumerable<CustomerMergeLink> links) =>
        links.Select(x => x.MergedIntoId).OfType<CustomerId>();

    private static CustomerMergeLink Current(CustomerMergeLink link, Dictionary<CustomerId, CustomerMergeLink> known)
    {
        for (var depth = 0; depth < MaxDepth && link.MergedIntoId is { } id && known.TryGetValue(id, out var next); depth++)
            link = next;
        return link;
    }
}
