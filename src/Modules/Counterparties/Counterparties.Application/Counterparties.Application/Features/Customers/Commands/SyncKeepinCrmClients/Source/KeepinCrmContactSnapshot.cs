namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;

/// <summary>One contact person of a KeepinCRM client with its own phones and e-mails (CP-002 R-02).</summary>
/// <param name="Id">The contact's KeepinCRM id; null when the answer has none.</param>
public sealed record KeepinCrmContactSnapshot(
    string? Id,
    string? Name,
    string? Position,
    IReadOnlyList<string> Phones,
    IReadOnlyList<string> Emails);
