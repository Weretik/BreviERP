namespace Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm;

/// <summary>What one import did.</summary>
/// <param name="Received">Agreements KeepinCRM returned (each id once).</param>
/// <param name="Added">New deals.</param>
/// <param name="Updated">Deals whose fields or lines changed.</param>
/// <param name="Unchanged">Deals already the same as in KeepinCRM: not touched.</param>
/// <param name="CustomerNotFound">Deals whose KeepinCRM client has no client in «Клієнти»: kept with the client's name only.</param>
/// <param name="ChangedInBrevi">Deals changed in Brevi since the import: left as they are (DEAL-002 D4).</param>
/// <param name="DeletedInBrevi">Deals deleted in Brevi: they stay deleted (DEAL-003 R-07).</param>
/// <param name="Skipped">Agreements that could not be saved, as «#id: reason».</param>
public sealed record ImportDealsFromKeepinCrmResponse(
    int Received,
    int Added,
    int Updated,
    int Unchanged,
    int CustomerNotFound,
    int ChangedInBrevi,
    int DeletedInBrevi,
    IReadOnlyList<string> Skipped);
