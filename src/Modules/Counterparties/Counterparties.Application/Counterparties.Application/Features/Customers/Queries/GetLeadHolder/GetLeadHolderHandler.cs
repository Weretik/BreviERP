using System.Globalization;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Contracts.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetLeadHolder;

public sealed class GetLeadHolderHandler(ICustomerReadRepository repository) : IQueryHandler<GetLeadHolderQuery, CustomerRef?>
{
    public async ValueTask<CustomerRef?> Handle(GetLeadHolderQuery query, CancellationToken cancellationToken) =>
        await repository.FirstOrDefaultAsync(
            new LeadHolderSpec(query.LeadId.ToString(CultureInfo.InvariantCulture)), cancellationToken);
}
