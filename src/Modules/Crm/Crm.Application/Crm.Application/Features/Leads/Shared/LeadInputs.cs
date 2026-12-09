namespace Crm.Application.Features.Leads.Shared;

/// <param name="NextContactAt">Required for callback, talking and offer results; ignored for results that close.</param>
/// <param name="RequestId">New for every form; a repeat with the same id returns the lead without a second call.</param>
public sealed record RecordLeadCallInput(long ResultId, string? Comment, DateTimeOffset? NextContactAt, int Version,
    Guid? RequestId = null);

/// <param name="Outcome">`Retry`, `Callback`, `Talking`, `Offer`, `Client` or `Closed`.</param>
/// <param name="RetryDays">Only for `Retry`: days until the next try when no date is given (1–60, default 1).</param>
public sealed record SaveLeadCallResultInput(string Name, string Outcome, int? RetryDays, bool IsActive, int Position);

public sealed record SaveLeadCategoryInput(string? Description);

/// <summary>«Додати лід» (R-15). <paramref name="RequestId"/> is new for every form; a repeat returns the first lead.</summary>
/// <param name="TakeForMe">Takes the new lead for the signed-in user at once.</param>
public sealed record CreateLeadInput(
    Guid? RequestId,
    string Company,
    string Phone,
    string? Email,
    string? Region,
    string? Industry,
    string? WhomToCall,
    string? Comment,
    bool TakeForMe);

/// <summary>«Менеджер» of a lead (R-14): <paramref name="OwnerUserId"/> null frees it; <paramref name="Version"/> as loaded.</summary>
public sealed record AssignLeadOwnerInput(int? OwnerUserId, int Version);
