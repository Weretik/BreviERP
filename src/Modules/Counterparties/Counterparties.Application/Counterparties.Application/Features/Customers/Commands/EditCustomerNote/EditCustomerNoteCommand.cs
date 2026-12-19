using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;

namespace Counterparties.Application.Features.Customers.Commands.EditCustomerNote;

/// <summary>
/// «Редагувати» a note of a client card (правка 19.12 п.3): a new text; the date written and the author stay, the card's
/// history keeps the old and the new text.
/// </summary>
public sealed record EditCustomerNoteCommand(Guid CustomerId, Guid NoteId, string Text, Guid RequestId,
    CustomerActor Actor) : ICommand<Result<CustomerDetail>>;
