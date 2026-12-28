using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Tasks.Shared;
using Crm.Domain.Leads;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.Enums;

namespace Crm.Application.Features.MyDay.Queries.GetMyDay;

/// <summary>Which own tasks «Мій день» lists (R-17, правка 74) and their projection.</summary>
internal static class MyDayTaskReader
{
    /// <summary>
    /// A chosen day: every task due that day, also done. No day: open tasks due before the end of today or urgent.
    /// </summary>
    public static IQueryable<ManagerTask> ToDo(this IQueryable<ManagerTask> tasks, DateOnly? day, DateTimeOffset now)
    {
        if (day is { } chosen)
        {
            var (start, end) = (LeadClock.StartOf(chosen), LeadClock.StartOf(chosen.AddDays(1)));
            return tasks.Where(x => x.DueAt >= start && x.DueAt < end);
        }
        var endOfToday = LeadClock.EndOfToday(now);
        return tasks.Where(x => x.Status != ManagerTaskStatus.Done && (x.DueAt < endOfToday || x.IsUrgent));
    }

    /// <summary>Open tasks past their due time that the list of the chosen day does not already show.</summary>
    public static IQueryable<ManagerTask> OverdueOutside(this IQueryable<ManagerTask> tasks, DateOnly day,
        DateTimeOffset now)
    {
        var (start, end) = (LeadClock.StartOf(day), LeadClock.StartOf(day.AddDays(1)));
        return tasks.Where(x => x.Status != ManagerTaskStatus.Done && x.DueAt < now && (x.DueAt < start || x.DueAt >= end));
    }

    /// <summary>Overdue first, then urgent, then by due time; done ones last.</summary>
    public static async Task<IReadOnlyList<MyDayTaskResponse>> ReadAsync(IQueryable<ManagerTask> tasks,
        IQueryable<Lead> leads, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var rows = await tasks
            .OrderBy(x => x.Status == ManagerTaskStatus.Done)
            .ThenByDescending(x => x.DueAt < now)
            .ThenByDescending(x => x.IsUrgent)
            .ThenBy(x => x.DueAt)
            .Select(x => new
            {
                Id = x.Id.Value, x.Title, x.Description, x.Status, x.IsUrgent, x.DueAt,
                Author = x.AuthorUserId.Value, x.AuthorName, Assignee = x.AssigneeUserId.Value, x.CustomerPublicId,
                x.CustomerName, LeadId = x.LeadId == null ? (long?)null : x.LeadId.Value.Value,
                LeadCompany = leads.Where(lead => lead.Id == x.LeadId).Select(lead => lead.Company).FirstOrDefault(),
                StepsTotal = x.Steps.Count, StepsDone = x.Steps.Count(s => s.IsDone), x.Version,
            })
            .ToListAsync(cancellationToken);
        return rows.Select(x => new MyDayTaskResponse(
                x.Id, ManagerTask.NumberOf(x.Id), x.Title, x.Description, x.Status.ToString(),
                ManagerTask.LaneOf(x.Status, x.DueAt, x.IsUrgent, now).ToString(),
                MyDayTaskGroup.Of(x.Author, x.Assignee, x.CustomerPublicId, x.LeadId),
                x.IsUrgent, x.Status != ManagerTaskStatus.Done && x.DueAt < now, x.DueAt,
                new TaskPersonResponse(x.Author, x.AuthorName), x.CustomerPublicId, x.CustomerName, x.LeadId,
                x.StepsTotal, x.StepsDone, x.Version, x.LeadCompany))
            .ToArray();
    }
}
