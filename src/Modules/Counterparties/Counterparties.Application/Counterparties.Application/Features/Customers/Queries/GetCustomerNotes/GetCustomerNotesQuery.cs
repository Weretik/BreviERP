using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerNotes;

/// <summary>The notes of a client card, newest first (CP-002 R-07).</summary>
public sealed record GetCustomerNotesQuery(Guid CustomerId, CustomerActor Actor)
    : IQuery<Result<IReadOnlyList<CustomerNoteView>>>;
