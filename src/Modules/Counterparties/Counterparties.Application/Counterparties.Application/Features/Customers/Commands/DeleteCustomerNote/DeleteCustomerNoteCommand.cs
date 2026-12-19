using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;

namespace Counterparties.Application.Features.Customers.Commands.DeleteCustomerNote;

/// <summary>
/// «Видалити» a note of a client card (правка 19.12 п.3): only with the Delete action of «Контрагенти»; the card's
/// history keeps its text and the KeepinCRM sync does not bring it back.
/// </summary>
public sealed record DeleteCustomerNoteCommand(Guid CustomerId, Guid NoteId, Guid RequestId, CustomerActor Actor)
    : ICommand<Result<CustomerDetail>>;
