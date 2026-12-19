using BuildingBlocks.Domain.Results;
using Crm.Application.Abstractions.Customers;
using Crm.Application.Features.Tasks.Shared.Access;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Application.Features.Tasks.Shared.Building;

/// <summary>The client card an own task is given from (правка 19.12 п.54): it must be an active, not merged client.</summary>
internal static class OwnTaskCustomer
{
    public static async Task<DomainResult<ManagerTaskCustomer?>> FindAsync(ICrmCustomerReader customers,
        Guid? publicId, CancellationToken cancellationToken)
    {
        if (publicId is not { } id) return DomainResult<ManagerTaskCustomer?>.Success(null);
        var customer = await customers.FindActiveAsync(id, cancellationToken);
        return customer is null
            ? DomainResult<ManagerTaskCustomer?>.Failure(Error.Validation("Crm.Task.Customer.NotFound",
                TaskMessages.CustomerNotFound, "customerPublicId"))
            : DomainResult<ManagerTaskCustomer?>.Success(new ManagerTaskCustomer(id, customer.Name));
    }
}
