using Crm.Domain.Leads;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Application.Features.Leads.Shared.Calling;

/// <summary>The «Подзвонити» task of a call with a next contact (R-08).</summary>
public static class LeadCallTask
{
    /// <param name="customer">The client card the company already has, so the task shows on it (CARD-001).</param>
    public static ManagerTask Create(Lead lead, LeadCall call, ManagerTaskPerson assignee, DateTimeOffset dueAt,
        DateTimeOffset now, ManagerTaskCustomer? customer) =>
        ManagerTask.ForLeadCall(lead.Id, Draft(lead, call, assignee, dueAt) with
        {
            CustomerPublicId = customer?.PublicId,
            CustomerName = customer?.Name,
        }, assignee, now);

    private static ManagerTaskDraft Draft(Lead lead, LeadCall call, ManagerTaskPerson assignee, DateTimeOffset dueAt)
    {
        var lines = new List<string>
        {
            lead.SourceId is { } number
                ? $"Лід № {number} · останній дзвінок: {call.ResultName}."
                : $"Останній дзвінок: {call.ResultName}.",
        };
        if (call.Comment is not null) lines.Add(call.Comment);
        if (lead.CallReason is not null) lines.Add($"Привід для дзвінка: {lead.CallReason}");
        var title = LeadLimits.Cut($"Подзвонити: {lead.Company}", ManagerTaskLimits.TitleMaxLength)!;
        var description = LeadLimits.Cut(string.Join("\n", lines), ManagerTaskLimits.DescriptionMaxLength);
        return new ManagerTaskDraft(title, description, assignee, dueAt, false, null, null, []);
    }
}
