namespace Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;

/// <summary>
/// A KeepinCRM agreement («угода») as the import reads it. Every field but the id may be missing; names are the text
/// KeepinCRM shows. <paramref name="ClientId"/> is the KeepinCRM client id, <paramref name="ClientName"/> its company or
/// person. <paramref name="Jobs"/> is empty when the list did not send the lines.
/// </summary>
public sealed record KeepinCrmAgreement(
    long Id,
    string? Title,
    decimal? Total,
    string? Currency,
    string? StageName,
    string? FunnelName,
    string? ResponsibleName,
    string? ClientId,
    string? ClientName,
    string? Comment,
    string? Result,
    DateTimeOffset? CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? ClosedAt,
    IReadOnlyList<KeepinCrmAgreementJob> Jobs);
