namespace Counterparties.Api.Endpoints.Customers.AddCustomerNote;

/// <param name="RequestId">One per «Додати нотатку» attempt: a repeat returns the first answer.</param>
public sealed record AddCustomerNoteRequest(Guid RequestId, string Text);
