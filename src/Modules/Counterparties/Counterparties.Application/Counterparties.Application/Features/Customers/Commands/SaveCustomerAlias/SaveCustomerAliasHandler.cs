using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Shared.Mapping;
using Counterparties.Domain.Customers.Aliases;

namespace Counterparties.Application.Features.Customers.Commands.SaveCustomerAlias;

/// <summary>Through the root under its row lock and the requestId journal, so a repeat returns the first answer.</summary>
public sealed class SaveCustomerAliasHandler(ICustomerMutationStore store, TimeProvider clock)
    : ICommandHandler<SaveCustomerAliasCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(SaveCustomerAliasCommand command, CancellationToken cancellationToken) =>
        await store.ExecuteAsync("SaveCustomerAlias", command.RequestId, command.Actor, command, async (session, ct) =>
        {
            var customer = await session.LoadAsync(command.CustomerId, ct);
            if (customer is null || !command.Actor.CanAccess(customer)) return Result.NotFound();
            var saved = customer.SaveAlias(command.Actor.Author, command.ExpectedRevision,
                command.AliasId is { } id ? new CustomerAliasId(id) : null, command.Name, clock.GetUtcNow());
            if (saved.IsFailure) return saved.Error!.ToResult<CustomerDetail>();
            await session.FlushAsync(ct);
            return Result.Success(CustomerDetailMapper.Map(customer, command.Actor));
        }, cancellationToken);
}
