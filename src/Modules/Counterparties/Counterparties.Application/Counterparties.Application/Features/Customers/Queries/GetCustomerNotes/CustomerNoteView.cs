namespace Counterparties.Application.Features.Customers.Queries.GetCustomerNotes;

/// <summary>A note of a client card.</summary>
/// <param name="Source">«keepincrm» for a note from KeepinCRM, «brevi» otherwise.</param>
/// <param name="WrittenAt">When it was written in its source; null when the source does not say.</param>
public sealed record CustomerNoteView(Guid PublicId, string Text, string Source, DateTimeOffset? WrittenAt, string? AuthorName);
