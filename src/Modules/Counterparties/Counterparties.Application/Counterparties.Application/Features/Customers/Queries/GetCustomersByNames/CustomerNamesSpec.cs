using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByNames;

internal sealed record CustomerNamesRow(CustomerId Id, CustomerId? MergedIntoId, Guid PublicId, string DisplayName,
    string? LegalName, bool Active, List<string> LegalEntities, List<string> Aliases);

/// <summary>Every client with all its names: a few thousand short rows, matched in memory.</summary>
internal sealed class CustomerNamesSpec : Specification<Customer, CustomerNamesRow>
{
    public CustomerNamesSpec()
    {
        Query.AsNoTracking().AsSplitQuery().OrderBy(x => x.Id);
        Query.Select(x => new CustomerNamesRow(x.Id, x.MergedIntoId, x.PublicId, x.DisplayName, x.LegalName, x.Active,
            x.LegalEntities.Select(e => e.Name).ToList(), x.Aliases.Select(a => a.Name).ToList()));
    }
}
