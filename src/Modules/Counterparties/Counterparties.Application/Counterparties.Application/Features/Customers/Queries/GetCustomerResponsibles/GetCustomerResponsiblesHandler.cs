using Counterparties.Application.Abstractions.Customers.Staff;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerResponsibles;

public sealed class GetCustomerResponsiblesHandler(ICustomerStaffLookup staff)
    : IQueryHandler<GetCustomerResponsiblesQuery, IReadOnlyList<CustomerStaffMember>>
{
    public async ValueTask<IReadOnlyList<CustomerStaffMember>> Handle(GetCustomerResponsiblesQuery query,
        CancellationToken cancellationToken) =>
        await staff.ListAsync(cancellationToken);
}
