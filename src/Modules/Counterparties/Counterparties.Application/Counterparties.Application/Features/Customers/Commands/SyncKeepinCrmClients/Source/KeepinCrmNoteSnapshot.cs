namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;

/// <summary>A comment, note or the extra fields of a KeepinCRM client (CP-002 R-03).</summary>
/// <param name="Key">Stable within the client: <c>comment</c>, <c>note:&lt;id or hash&gt;</c> or <c>fields</c>.</param>
public sealed record KeepinCrmNoteSnapshot(string Key, string Text, DateTimeOffset? WrittenAt, string? Author);
