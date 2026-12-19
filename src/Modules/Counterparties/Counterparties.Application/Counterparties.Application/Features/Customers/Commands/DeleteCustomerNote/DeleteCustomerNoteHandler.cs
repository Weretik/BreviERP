using ActivityLog.Contracts.Actors;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Shared.Mapping;
using BuildingBlocks.Application;

namespace Counterparties.Application.Features.Customers.Commands.DeleteCustomerNote;

/// <summary>Deletes a note through the root (its row stays for the sync and the history) under the requestId journal, so a repeat returns the first answer.</summary>
public sealed class DeleteCustomerNoteHandler(ICustomerMutationStore store, IActivityActorNames names, TimeProvider clock)
    : ICommandHandler<DeleteCustomerNoteCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(DeleteCustomerNoteCommand command,
        CancellationToken cancellationToken)
    {
        var by = await names.FindAsync(command.Actor.UserId, cancellationToken)
                     ?? $"Користувач #{command.Actor.UserId}";
        return await store.ExecuteAsync("DeleteCustomerNote", command.RequestId, command.Actor,
            new { command.CustomerId, command.NoteId }, async (session, ct) =>
            {
                var customer = await session.LoadAsync(command.CustomerId, ct);
                if (customer is null || !command.Actor.CanAccess(customer)) return Result.NotFound();
                var removed = customer.RemoveNote(command.Actor.Author, command.NoteId, by, clock.GetUtcNow());
                if (removed.IsFailure) return removed.Error!.ToResult<CustomerDetail>();
                await session.FlushAsync(ct);
                return Result.Success(CustomerDetailMapper.Map(customer, command.Actor));
            }, cancellationToken);
    }
}
