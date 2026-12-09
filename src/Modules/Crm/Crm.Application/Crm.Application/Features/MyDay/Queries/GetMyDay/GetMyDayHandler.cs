using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.Enums;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Mapping;
using Crm.Application.Features.Tasks.Shared;

namespace Crm.Application.Features.MyDay.Queries.GetMyDay;

/// <summary>Reads projections without tracking (CQRS); nothing is loaded as an aggregate.</summary>
public sealed class GetMyDayHandler(ILeadStore store, TimeProvider clock)
    : IQueryHandler<GetMyDayQuery, Result<MyDayResponse>>
{
    public async ValueTask<Result<MyDayResponse>> Handle(GetMyDayQuery query, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var startOfDay = LeadClock.StartOfToday(now);
        var endOfDay = LeadClock.EndOfToday(now);
        var me = new UserId(query.UserId);

        var leads = await store.Leads.AsNoTracking()
            .Where(x => x.OwnerUserId == me && x.Stage != LeadStage.Client && x.Stage != LeadStage.Closed)
            .Where(x => x.CallCount == 0 || x.NextContactAt < endOfDay)
            .OrderByDescending(x => x.NextContactAt != null && x.NextContactAt < now)
            .ThenBy(x => x.NextContactAt == null)
            .ThenBy(x => x.NextContactAt)
            .ThenBy(x => x.Category)
            .ThenBy(x => x.TakenAt)
            .ToSummaries(now)
            .ToListAsync(cancellationToken);

        var rows = await store.ManagerTasks.AsNoTracking()
            .Where(x => x.AssigneeUserId == me && x.Status != ManagerTaskStatus.Done)
            .Where(x => x.DueAt < endOfDay || x.IsUrgent)
            .OrderByDescending(x => x.DueAt < now)
            .ThenByDescending(x => x.IsUrgent)
            .ThenBy(x => x.DueAt)
            .Select(x => new
            {
                Id = x.Id.Value, x.Title, x.Description, x.Status, x.IsUrgent, x.DueAt,
                Author = x.AuthorUserId.Value, x.AuthorName, Assignee = x.AssigneeUserId.Value, x.CustomerPublicId,
                x.CustomerName, LeadId = x.LeadId == null ? (long?)null : x.LeadId.Value.Value,
                StepsTotal = x.Steps.Count, StepsDone = x.Steps.Count(s => s.IsDone), x.Version,
            })
            .ToListAsync(cancellationToken);
        var tasks = rows.Select(x => new MyDayTaskResponse(
                x.Id, ManagerTask.NumberOf(x.Id), x.Title, x.Description, x.Status.ToString(),
                ManagerTask.LaneOf(x.Status, x.DueAt, x.IsUrgent, now).ToString(),
                MyDayTaskGroup.Of(x.Author, x.Assignee, x.CustomerPublicId, x.LeadId),
                x.IsUrgent, x.DueAt < now, x.DueAt, new TaskPersonResponse(x.Author, x.AuthorName),
                x.CustomerPublicId, x.CustomerName, x.LeadId, x.StepsTotal, x.StepsDone, x.Version))
            .ToArray();

        var callsToday = await store.LeadCalls
            .CountAsync(x => x.ByUserId == me && x.At >= startOfDay, cancellationToken);
        var free = await store.Leads.AsNoTracking()
            .CountAsync(x => x.OwnerUserId == null && x.Stage != LeadStage.Client && x.Stage != LeadStage.Closed,
                cancellationToken);
        var overdue = leads.Count(x => x.IsOverdue) + tasks.Count(x => x.IsOverdue);

        return Result.Success(new MyDayResponse(leads, tasks, free, overdue, callsToday, now));
    }
}
