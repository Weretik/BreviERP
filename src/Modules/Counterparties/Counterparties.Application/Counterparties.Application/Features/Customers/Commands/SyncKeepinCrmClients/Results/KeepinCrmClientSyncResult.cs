namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;

/// <summary>Outcome of «Оновити з KeepinCRM» for clients. <paramref name="Applied"/> is false for a preview.</summary>
/// <param name="Created">New Brevi clients.</param>
/// <param name="Updated">Brevi clients where anything changed: details, contacts, notes or the creation date.</param>
/// <param name="Deactivated">Linked clients missing from KeepinCRM: marked not used, never deleted.</param>
/// <param name="Deleted">Brevi clients without a KeepinCRM link that were deleted (only with removeUnlinked).</param>
/// <param name="HiddenInUse">Brevi clients without a KeepinCRM link that quotes use: hidden instead of deleted.</param>
/// <param name="SyncedAt">Time stamped on linked clients; null for a preview.</param>
/// <param name="KeptBreviEdits">Client details and contacts changed in Brevi that the sync left as they are (CP-002 R-04).</param>
/// <param name="WithoutCreatedAt">KeepinCRM clients without a creation date in the answer (CP-002 R-01).</param>
public sealed record KeepinCrmClientSyncResult(
    bool Applied,
    int Received,
    int Created,
    int Updated,
    int Unchanged,
    IReadOnlyList<string> Deactivated,
    IReadOnlyList<string> Deleted,
    IReadOnlyList<string> HiddenInUse,
    DateTimeOffset? SyncedAt = null,
    int KeptBreviEdits = 0,
    int WithoutCreatedAt = 0);
