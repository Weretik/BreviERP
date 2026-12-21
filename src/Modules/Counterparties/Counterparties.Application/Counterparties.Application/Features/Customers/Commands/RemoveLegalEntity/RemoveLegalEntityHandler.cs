using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Shared.Mapping;

namespace Counterparties.Application.Features.Customers.Commands.RemoveLegalEntity;

/// <summary>Through the root under its row lock and the requestId journal, so a repeat returns the first answer.</summary>
public sealed class RemoveLegalEntityHandler(ICustomerMutationStore store, TimeProvider clock)
    : ICommandHandler<RemoveLegalEntityCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(RemoveLegalEntityCommand command, CancellationToken cancellationToken) =>
        await store.ExecuteAsync("RemoveLegalEntity", command.RequestId, command.Actor, command, async (session, ct) =>
        {
            var customer = await session.LoadAsync(command.CustomerId, ct);
            if (customer is null || !command.Actor.CanAccess(customer)) return Result.NotFound();
            var removed = customer.RemoveLegalEntity(command.Actor.Author, command.ExpectedRevision,
                new CustomerLegalEntityId(command.LegalEntityId), clock.GetUtcNow());
            if (removed.IsFailure) return removed.Error!.ToResult<CustomerDetail>();
            await session.FlushAsync(ct);
            return Result.Success(CustomerDetailMapper.Map(customer, command.Actor));
        }, cancellationToken);
}
