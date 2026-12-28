using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Tasks.Shared;

namespace Crm.Application.Features.MyDay.Queries.GetMyDay;

/// <summary>«Мій день» (R-17); with a chosen day the lists are of that day (правка 74).</summary>
/// <param name="Leads">Own open leads never called or due before the end of the Kyiv day, overdue first.</param>
/// <param name="Tasks">
/// Own open tasks due before the end of the Kyiv day or urgent, overdue first, then urgent. With a chosen day: every own
/// task due that day, done ones last.
/// </param>
/// <param name="FreeLeads">Open leads nobody has.</param>
/// <param name="Overdue">Overdue leads and tasks of the lists.</param>
/// <param name="CallsToday">Own calls since the start of the Kyiv day.</param>
/// <param name="OverdueTasks">With a chosen day: own open tasks of other days past their due time, oldest first; else empty.</param>
public sealed record MyDayResponse(
    IReadOnlyList<LeadSummaryResponse> Leads,
    IReadOnlyList<MyDayTaskResponse> Tasks,
    int FreeLeads,
    int Overdue,
    int CallsToday,
    DateTimeOffset At,
    IReadOnlyList<MyDayTaskResponse> OverdueTasks);

/// <summary>A task of «Мій день».</summary>
/// <param name="Group">`FromManager` (given by somebody else), `Crm` (linked to a client or a lead) or `Own` (R-17).</param>
/// <param name="Lane">`Overdue`, `Urgent`, `Active` or `Done` (only with a chosen day).</param>
public sealed record MyDayTaskResponse(
    long Id,
    string Number,
    string Title,
    string? Description,
    string Status,
    string Lane,
    string Group,
    bool IsUrgent,
    bool IsOverdue,
    DateTimeOffset DueAt,
    TaskPersonResponse Author,
    Guid? CustomerPublicId,
    string? CustomerName,
    long? LeadId,
    int StepsTotal,
    int StepsDone,
    int Version,
    string? LeadCompany);
