using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views.Names;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerNames;

public sealed class GetCustomerNamesHandler(ICustomerReadRepository customers)
    : IQueryHandler<GetCustomerNamesQuery, Result<CustomerNamesView>>
{
    public async ValueTask<Result<CustomerNamesView>> Handle(GetCustomerNamesQuery query,
        CancellationToken cancellationToken) =>
        await customers.FirstOrDefaultAsync(new CustomerNamesSpec(query.CustomerId), cancellationToken) is { } names
            ? Result.Success(names)
            : Result.NotFound();
}
