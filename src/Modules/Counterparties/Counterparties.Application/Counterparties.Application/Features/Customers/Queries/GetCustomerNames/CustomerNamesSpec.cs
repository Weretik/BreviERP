using Counterparties.Application.Abstractions.Customers.Views.Names;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerNames;

/// <summary>A projection of the card's entities and names, without the owner scope (CP-004 R-08); a merged card has none.</summary>
internal sealed class CustomerNamesSpec : SingleResultSpecification<Customer, CustomerNamesView>
{
    public CustomerNamesSpec(Guid publicId)
    {
        Query.AsNoTracking().AsSplitQuery().Where(x => x.PublicId == publicId && x.MergedIntoId == null);
        Query.Select(x => new CustomerNamesView(
            x.LegalEntities.OrderByDescending(e => e.IsPrimary).ThenBy(e => e.CreatedAt).ThenBy(e => e.Id)
                .Select(e => new LegalEntityView(e.Id.Value, e.Name, e.TaxCode, e.Iban, e.Address, e.IsPrimary)).ToList(),
            x.Aliases.OrderBy(a => a.CreatedAt).ThenBy(a => a.Id)
                .Select(a => new CustomerAliasView(a.Id.Value, a.Name)).ToList()));
    }
}
