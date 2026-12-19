namespace Counterparties.Api.Endpoints.Customers.EditCustomerNote;

/// <param name="RequestId">One per «Зберегти» attempt: a repeat returns the first answer.</param>
public sealed record EditCustomerNoteRequest(Guid RequestId, string Text);
