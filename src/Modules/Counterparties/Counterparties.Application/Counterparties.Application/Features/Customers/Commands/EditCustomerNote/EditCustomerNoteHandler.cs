using ActivityLog.Contracts.Actors;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Shared.Mapping;
using BuildingBlocks.Application;

namespace Counterparties.Application.Features.Customers.Commands.EditCustomerNote;

/// <summary>Changes a note through the root under the requestId journal, so a repeat returns the first answer.</summary>
public sealed class EditCustomerNoteHandler(ICustomerMutationStore store, IActivityActorNames names, TimeProvider clock)
    : ICommandHandler<EditCustomerNoteCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(EditCustomerNoteCommand command,
        CancellationToken cancellationToken)
    {
        var editor = await names.FindAsync(command.Actor.UserId, cancellationToken)
                     ?? $"Користувач #{command.Actor.UserId}";
        return await store.ExecuteAsync("EditCustomerNote", command.RequestId, command.Actor,
            new { command.CustomerId, command.NoteId, command.Text }, async (session, ct) =>
            {
                var customer = await session.LoadAsync(command.CustomerId, ct);
                if (customer is null || !command.Actor.CanAccess(customer)) return Result.NotFound();
                var edited = customer.EditNote(command.Actor.Author, command.NoteId, command.Text, editor,
                    clock.GetUtcNow());
                if (edited.IsFailure) return edited.Error!.ToResult<CustomerDetail>();
                await session.FlushAsync(ct);
                return Result.Success(CustomerDetailMapper.Map(customer, command.Actor));
            }, cancellationToken);
    }
}
