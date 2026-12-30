using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCurrentCustomers;

internal sealed record CustomerMergeLink(CustomerId Id, Guid PublicId, CustomerId? MergedIntoId, string Name, bool Active);

internal sealed class MergeLinksByPublicIdSpec : Specification<Customer, CustomerMergeLink>
{
    public MergeLinksByPublicIdSpec(List<Guid> publicIds)
    {
        Query.AsNoTracking().Where(x => publicIds.Contains(x.PublicId));
        Query.Select(x => new CustomerMergeLink(x.Id, x.PublicId, x.MergedIntoId, x.DisplayName, x.Active));
    }
}

internal sealed class MergeLinksByIdSpec : Specification<Customer, CustomerMergeLink>
{
    public MergeLinksByIdSpec(List<CustomerId> ids)
    {
        Query.AsNoTracking().Where(x => ids.Contains(x.Id));
        Query.Select(x => new CustomerMergeLink(x.Id, x.PublicId, x.MergedIntoId, x.DisplayName, x.Active));
    }
}
