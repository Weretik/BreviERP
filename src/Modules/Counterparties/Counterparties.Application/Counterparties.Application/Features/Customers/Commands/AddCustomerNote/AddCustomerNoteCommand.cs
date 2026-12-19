using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;

namespace Counterparties.Application.Features.Customers.Commands.AddCustomerNote;

/// <summary>«Додати нотатку» on a client card (19.12.2026): the note is saved with the date and the author.</summary>
public sealed record AddCustomerNoteCommand(Guid CustomerId, string Text, Guid RequestId, CustomerActor Actor)
    : ICommand<Result<CustomerDetail>>;
