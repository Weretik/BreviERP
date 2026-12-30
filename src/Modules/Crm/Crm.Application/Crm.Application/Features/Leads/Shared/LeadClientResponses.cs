namespace Crm.Application.Features.Leads.Shared;

/// <summary>The client card a lead became (LEAD-003).</summary>
/// <param name="CustomerPublicId">The card the lead is on now: the surviving one after a merge.</param>
public sealed record LeadClientLinkResponse(Guid CustomerPublicId, string Name, DateTimeOffset At, LeadPersonResponse By);

/// <summary>What the window «Перетворити на клієнта» shows before anything is saved.</summary>
/// <param name="NeedsResponsible">The lead has no manager, or the manager's account is off: one must be chosen.</param>
/// <param name="Phones">What the client card will get from the lead.</param>
public sealed record LeadClientMatchesResponse(
    IReadOnlyList<LeadClientMatchResponse> Items,
    bool NeedsResponsible,
    IReadOnlyList<string> Phones,
    IReadOnlyList<string> Emails);

/// <param name="Active">False for a card marked not used: it cannot be chosen.</param>
/// <param name="IsSame">Surely this company (`Lead`, `KeepinCrm`, `TaxCode`): a new card is refused.</param>
/// <param name="Reasons">`Lead`, `KeepinCrm`, `TaxCode`, `Phone`, `Email`, `Name`; the surest first.</param>
public sealed record LeadClientMatchResponse(
    Guid CustomerPublicId,
    string Name,
    string? TaxCode,
    string? ResponsibleName,
    bool Active,
    bool IsSame,
    IReadOnlyList<string> Reasons);

/// <summary>A lead in the card of the client it became: who worked with it, the note and the calls, newest first.</summary>
public sealed record CustomerLeadResponse(
    long Id,
    string Company,
    string Source,
    LeadPersonResponse? Owner,
    DateTimeOffset ConvertedAt,
    LeadPersonResponse ConvertedBy,
    string? Note,
    IReadOnlyList<LeadCallResponse> Calls);
