using Counterparties.Application.Abstractions.Customers;
using Counterparties.Contracts.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetActiveCustomer;

public sealed class GetActiveCustomerHandler(ICustomerReadRepository repository)
    : IQueryHandler<GetActiveCustomerQuery, CustomerRef?>
{
    public async ValueTask<CustomerRef?> Handle(GetActiveCustomerQuery query, CancellationToken cancellationToken) =>
        await repository.FirstOrDefaultAsync(new ActiveCustomerSpec(query.PublicId), cancellationToken);
}
