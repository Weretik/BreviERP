namespace Crm.Application.Features.Leads.Shared;

public sealed record LeadPersonResponse(int UserId, string Name);

/// <summary>A row of the «Ліди» table and of the «Мій день» queue (R-19).</summary>
/// <param name="SourceId">The sheet «ID»; null for a lead that was never in the sheet.</param>
/// <param name="Source">`Sheet`, `KeepinCrm` or `Manual` (R-13).</param>
/// <param name="LastOutcome">The outcome of the last result (`Retry`, `Callback`, `Talking`, `Offer`, `Client`, `Closed`) for its colour.</param>
/// <param name="LastComment">The comment of the latest call that had one.</param>
/// <param name="Contacts">Phones and other open contacts as written; the admin finds the phone in it.</param>
/// <param name="IsConverted">The lead has a client card; a `Client` stage without it is an old «Перенесено в CRM» mark.</param>
public sealed record LeadSummaryResponse(
    long Id,
    int? SourceId,
    string Company,
    string? Category,
    string? Region,
    string? Industry,
    string? CallReason,
    string Stage,
    LeadPersonResponse? Owner,
    string? LastResultName,
    DateTimeOffset? LastCallAt,
    DateTimeOffset? NextContactAt,
    bool IsOverdue,
    int CallCount,
    DateOnly? AddedOn,
    bool InSheet,
    int Version,
    string Source,
    string? LastOutcome,
    string? LastComment,
    string? Contacts,
    string? Email,
    string? WhomToCall,
    bool IsConverted);

/// <param name="Free">Counts for the filter chips; they ignore the chosen chip but follow search and category.</param>
public sealed record LeadPageResponse(
    IReadOnlyList<LeadSummaryResponse> Items,
    int Page,
    int PageSize,
    int Total,
    int Mine,
    int Free,
    int All);

public sealed record LeadCallResponse(
    long Id,
    LeadPersonResponse By,
    DateTimeOffset At,
    long ResultId,
    string ResultName,
    string Outcome,
    string? Comment,
    DateTimeOffset? NextContactAt);

/// <param name="OpenTaskId">The open «Подзвонити» task in «Мої завдання», if any.</param>
/// <param name="Note">The comment written when the lead was added, or the KeepinCRM comment.</param>
/// <param name="Client">The client card the lead became (LEAD-003); null while it is a lead.</param>
public sealed record LeadDetailResponse(
    long Id,
    int? SourceId,
    string Company,
    string? Category,
    string? CategoryDescription,
    DateOnly? AddedOn,
    string? Region,
    string? Industry,
    string? Scale,
    string? Signal,
    DateOnly? SignalDate,
    string? FactOrPlan,
    string? SignalUrl,
    string? VolumeReason,
    string? Offer,
    string? Website,
    string? Contacts,
    string? WhomToCall,
    string? TenderCheck,
    string? CallReason,
    string? Reliability,
    string? Email,
    string? SheetNotes,
    bool InSheet,
    string Stage,
    LeadPersonResponse? Owner,
    DateTimeOffset? TakenAt,
    string? LastResultName,
    DateTimeOffset? LastCallAt,
    DateTimeOffset? NextContactAt,
    bool IsOverdue,
    int CallCount,
    long? OpenTaskId,
    IReadOnlyList<LeadCallResponse> Calls,
    int Version,
    string Source,
    long? KeepinCrmClientId,
    string? Note,
    string? LastOutcome,
    string? LastComment,
    LeadClientLinkResponse? Client);

/// <summary>«Мій день» (R-09).</summary>
/// <param name="Queue">Own open leads due by the end of today or never called: overdue and today first, then new.</param>
/// <param name="Later">Own open leads planned after today, the nearest first (up to 50).</param>
public sealed record LeadMyDayResponse(
    IReadOnlyList<LeadSummaryResponse> Queue,
    IReadOnlyList<LeadSummaryResponse> Later,
    int CallsToday,
    int PlannedToday,
    int Free);

public sealed record LeadCallResultResponse(long Id, string Name, string Outcome, int? RetryDays, bool IsActive, int Position);

public sealed record LeadCategoryResponse(string Code, string? Description, int Leads);

/// <summary>An active Manager the lead can be given to (R-14).</summary>
public sealed record LeadManagerResponse(int UserId, string Name);
