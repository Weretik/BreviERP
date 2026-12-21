namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;

/// <summary>One KeepinCRM client (GET /clients with q[lead_false]=true): leads are not clients.</summary>
/// <param name="Company">«Компанія»; empty for a private person.</param>
/// <param name="Person">Contact person; the name of a private person.</param>
/// <param name="Phones">The client's own phones (not those of its contact persons).</param>
/// <param name="Archived">Archived in KeepinCRM: kept in Brevi as not used.</param>
/// <param name="CreatedAt">When the client was created in KeepinCRM; null when the answer has no such field (CP-002 R-01).</param>
/// <param name="Contacts">Its contact persons; null when the answer has no contacts field, so none are retired.</param>
/// <param name="Notes">Its comment, notes and extra fields (CP-002 R-03).</param>
/// <param name="Profile">Its «Вид діяльності» and «Кількість працівників»; null when it has neither field (CP-002 R-09).</param>
/// <param name="ResponsibleName">The name of its main responsible; null when it has none (CP-002 R-10).</param>
public sealed record KeepinCrmClientSnapshot(
    string KeepinCrmId,
    string? Company,
    string? Person,
    IReadOnlyList<string> Phones,
    IReadOnlyList<string> Emails,
    bool Archived,
    DateTimeOffset? CreatedAt = null,
    IReadOnlyList<KeepinCrmContactSnapshot>? Contacts = null,
    IReadOnlyList<KeepinCrmNoteSnapshot>? Notes = null,
    KeepinCrmClientProfile? Profile = null,
    string? ResponsibleName = null);
