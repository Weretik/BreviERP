using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByTaxIds;

internal sealed class CustomersByTaxIdsSpec : Specification<Customer, CustomerTaxIdMatch>
{
    public CustomersByTaxIdsSpec(List<string> taxIds)
    {
        Query.AsNoTracking()
            .Where(x => x.MergedIntoId == null && x.Active && x.LegalEntities.Any(e => e.TaxCode != null && taxIds.Contains(e.TaxCode)))
            .OrderBy(x => x.DisplayName);
        Query.SelectMany(x => x.LegalEntities.Where(e => e.TaxCode != null && taxIds.Contains(e.TaxCode))
            .Select(e => new CustomerTaxIdMatch(x.PublicId, x.DisplayName, x.Active, e.Id.Value, e.Name, e.TaxCode!)));
    }
}
