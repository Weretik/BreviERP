using ActivityLog.Contracts.Actors;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Shared.Mapping;
using BuildingBlocks.Application;

namespace Counterparties.Application.Features.Customers.Commands.AddCustomerNote;

/// <summary>
/// Adds a note under the requestId journal, so a repeat returns the first answer. The author's name is taken from
/// Identity once, through the port «Журнал дій» declares (ADR-0019), and kept with the note.
/// </summary>
public sealed class AddCustomerNoteHandler(ICustomerMutationStore store, IActivityActorNames names, TimeProvider clock)
    : ICommandHandler<AddCustomerNoteCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(AddCustomerNoteCommand command,
        CancellationToken cancellationToken)
    {
        var author = await names.FindAsync(command.Actor.UserId, cancellationToken)
                     ?? $"Користувач #{command.Actor.UserId}";
        return await store.ExecuteAsync("AddCustomerNote", command.RequestId, command.Actor,
            new { command.CustomerId, command.Text }, async (session, ct) =>
            {
                var customer = await session.LoadAsync(command.CustomerId, ct);
                if (customer is null || !command.Actor.CanAccess(customer)) return Result.NotFound();
                var added = customer.AddNote(command.Text, author, clock.GetUtcNow());
                if (added.IsFailure) return added.Error!.ToResult<CustomerDetail>();
                await session.FlushAsync(ct);
                return Result.Success(CustomerDetailMapper.Map(customer, command.Actor));
            }, cancellationToken);
    }
}
