namespace Crm.Application.Features.Leads.Shared;

/// <summary>
/// «Синхронізувати зараз» (R-03, R-16): the counts of the sheet (zero when only KeepinCRM ran) and, when KeepinCRM was
/// read in the same run, its counts or its error. A KeepinCRM failure does not fail the sheet sync.
/// </summary>
public sealed record LeadSyncResponse(
    int Rows,
    int Added,
    int Updated,
    int Gone,
    int Skipped,
    DateTimeOffset At,
    int Duplicates,
    string? Warning,
    LeadKeepinSyncResponse? Keepin = null);

/// <summary>The KeepinCRM leads import (R-16); <paramref name="Error"/> is set when KeepinCRM could not be read.</summary>
/// <param name="Linked">Leads of another source with the same company, now linked to KeepinCRM.</param>
/// <param name="Skipped">KeepinCRM leads without a name or with the name of another KeepinCRM lead.</param>
public sealed record LeadKeepinSyncResponse(
    int Received,
    int Added,
    int Linked,
    int Updated,
    int Skipped,
    string? Warning,
    string? Error);

public sealed record LeadSyncStateResponse(
    DateTimeOffset? LastRunAt,
    DateTimeOffset? LastSuccessAt,
    int Rows,
    int Added,
    int Updated,
    string? Error,
    string? Warning);

/// <summary>A manager row of «Зведення» for the period.</summary>
/// <param name="ReachedPercent">Calls whose result is not «не дозвонились»-like, of all calls; null without calls.</param>
/// <param name="Overdue">Own open leads whose next contact has passed (now, not the period).</param>
public sealed record LeadManagerStatsResponse(
    LeadPersonResponse Manager,
    int InWork,
    int Calls,
    int? ReachedPercent,
    int Offers,
    int Clients,
    int Overdue);

public sealed record LeadCountResponse(string Name, int Count);

public sealed record LeadIndustryStatsResponse(string Industry, IReadOnlyList<LeadCountResponse> Categories, int Total);

/// <summary>«Адміністрування › Ліди»: the old «Сводка» (R-10).</summary>
public sealed record LeadStatsResponse(
    DateOnly From,
    DateOnly To,
    int Total,
    int Free,
    int InWork,
    int Offer,
    int Clients,
    int Closed,
    int Overdue,
    int CallsInPeriod,
    int AddedInPeriod,
    IReadOnlyList<LeadManagerStatsResponse> Managers,
    IReadOnlyList<LeadCountResponse> Results,
    IReadOnlyList<LeadIndustryStatsResponse> Industries,
    IReadOnlyList<string> Categories,
    LeadSyncStateResponse? Sync,
    LeadSyncStateResponse? KeepinSync = null);
