using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerLinkKeys;

internal sealed record CustomerLinkKey(long Id, Guid PublicId, string Name);

/// <summary>The card itself: a client that was not merged into another.</summary>
internal sealed class CustomerLinkKeySpec : SingleResultSpecification<Customer, CustomerLinkKey>
{
    public CustomerLinkKeySpec(Guid publicId)
    {
        Query.AsNoTracking().Where(x => x.PublicId == publicId && x.MergedIntoId == null);
        Query.Select(x => new CustomerLinkKey(x.Id.Value, x.PublicId, x.DisplayName.Trim()));
    }
}

/// <summary>The clients merged into any of <paramref name="survivors"/>.</summary>
internal sealed class MergedCustomerLinkKeysSpec : Specification<Customer, CustomerLinkKey>
{
    public MergedCustomerLinkKeysSpec(IReadOnlyCollection<CustomerId> survivors)
    {
        var ids = survivors.Select(x => (CustomerId?)x).ToList();
        Query.AsNoTracking().Where(x => ids.Contains(x.MergedIntoId));
        Query.Select(x => new CustomerLinkKey(x.Id.Value, x.PublicId, x.DisplayName.Trim()));
    }
}
