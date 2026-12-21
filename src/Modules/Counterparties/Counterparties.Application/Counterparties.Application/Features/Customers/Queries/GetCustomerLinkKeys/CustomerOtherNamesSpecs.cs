using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerLinkKeys;

internal sealed record CustomerOtherNames(string DisplayName, IReadOnlyList<string> LegalEntities, IReadOnlyList<string> Aliases);

/// <summary>Legal entities and alternative names of these clients (CP-004 R-04).</summary>
internal sealed class CustomerOtherNamesSpec : Specification<Customer, CustomerOtherNames>
{
    public CustomerOtherNamesSpec(List<CustomerId> ids)
    {
        Query.AsNoTracking().AsSplitQuery().Where(x => ids.Contains(x.Id)).OrderBy(x => x.Id);
        Query.Select(x => new CustomerOtherNames(x.DisplayName,
            x.LegalEntities.Select(e => e.Name).ToList(), x.Aliases.Select(a => a.Name).ToList()));
    }
}

/// <summary>Other, not merged clients that have one of these normalized names in any of their names.</summary>
internal sealed class CustomersWithNamesSpec : Specification<Customer, CustomerOtherNames>
{
    public CustomersWithNamesSpec(List<string> normalizedNames, List<CustomerId> except)
    {
        Query.AsNoTracking().AsSplitQuery().Where(x => x.MergedIntoId == null && !except.Contains(x.Id)
            && (normalizedNames.Contains(x.NormalizedName)
                || x.LegalEntities.Any(e => normalizedNames.Contains(e.Name.ToUpper()))
                || x.Aliases.Any(a => normalizedNames.Contains(a.Name.ToUpper())))).OrderBy(x => x.Id);
        Query.Select(x => new CustomerOtherNames(x.DisplayName,
            x.LegalEntities.Select(e => e.Name).ToList(), x.Aliases.Select(a => a.Name).ToList()));
    }
}
