using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Shared.Mapping;
using Counterparties.Domain.Customers.Aliases;

namespace Counterparties.Application.Features.Customers.Commands.RemoveCustomerAlias;

/// <summary>Through the root under its row lock and the requestId journal, so a repeat returns the first answer.</summary>
public sealed class RemoveCustomerAliasHandler(ICustomerMutationStore store, TimeProvider clock)
    : ICommandHandler<RemoveCustomerAliasCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(RemoveCustomerAliasCommand command, CancellationToken cancellationToken) =>
        await store.ExecuteAsync("RemoveCustomerAlias", command.RequestId, command.Actor, command, async (session, ct) =>
        {
            var customer = await session.LoadAsync(command.CustomerId, ct);
            if (customer is null || !command.Actor.CanAccess(customer)) return Result.NotFound();
            var removed = customer.RemoveAlias(command.Actor.Author, command.ExpectedRevision,
                new CustomerAliasId(command.AliasId), clock.GetUtcNow());
            if (removed.IsFailure) return removed.Error!.ToResult<CustomerDetail>();
            await session.FlushAsync(ct);
            return Result.Success(CustomerDetailMapper.Map(customer, command.Actor));
        }, cancellationToken);
}
