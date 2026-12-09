using Ardalis.Result;
using Counterparties.Application.Abstractions.Customers.Views;

namespace Counterparties.Application.Abstractions.Customers;

public interface ICustomerMutationStore
{
    Task<Result<CustomerDetail>> ExecuteAsync(string operation, Guid requestId, CustomerActor actor, object intent,
        Func<ICustomerWriteSession, CancellationToken, Task<Result<CustomerDetail>>> work,
        CancellationToken cancellationToken);
}
