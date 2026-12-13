namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Views;

/// <summary>One history line of a client card (CP-002 R-06).</summary>
/// <param name="AuthorUserId">The staff account; null for the KeepinCRM sync.</param>
/// <param name="Action">Created, Imported, Changed, ContactAdded, ContactChanged, Merged or MergedInto.</param>
/// <param name="Subject">The contact or merged client the line is about.</param>
public sealed record CustomerChangeView(
    DateTimeOffset OccurredAt,
    int? AuthorUserId,
    string AuthorName,
    string Action,
    string? Subject,
    IReadOnlyList<CustomerChangeFieldView> Changes);
