using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Enums;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Mapping;

namespace Crm.Application.Features.MyDay.Queries.GetMyDay;

/// <summary>Reads projections without tracking (CQRS); nothing is loaded as an aggregate.</summary>
public sealed class GetMyDayHandler(ILeadStore store, TimeProvider clock)
    : IQueryHandler<GetMyDayQuery, Result<MyDayResponse>>
{
    public async ValueTask<Result<MyDayResponse>> Handle(GetMyDayQuery query, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var startOfDay = LeadClock.StartOfToday(now);
        var me = new UserId(query.UserId);

        var leads = await LeadsOf(query, now)
            .OrderByDescending(x => x.NextContactAt != null && x.NextContactAt < now)
            .ThenBy(x => x.NextContactAt == null)
            .ThenBy(x => x.NextContactAt)
            .ThenBy(x => x.Category)
            .ThenBy(x => x.TakenAt)
            .ToSummaries(now)
            .ToListAsync(cancellationToken);

        var mine = store.ManagerTasks.AsNoTracking().Where(x => x.AssigneeUserId == me);
        var tasks = await MyDayTaskReader.ReadAsync(mine.ToDo(query.Date, now), store.Leads, now, cancellationToken);
        var overdueTasks = query.Date is { } day
            ? await MyDayTaskReader.ReadAsync(mine.OverdueOutside(day, now), store.Leads, now, cancellationToken)
            : [];

        var callsToday = await store.LeadCalls
            .CountAsync(x => x.ByUserId == me && x.At >= startOfDay, cancellationToken);
        var free = await store.Leads.AsNoTracking()
            .CountAsync(x => x.OwnerUserId == null && x.Stage != LeadStage.Client && x.Stage != LeadStage.Closed,
                cancellationToken);
        var overdue = leads.Count(x => x.IsOverdue) + tasks.Count(x => x.IsOverdue) + overdueTasks.Count;

        return Result.Success(new MyDayResponse(leads, tasks, free, overdue, callsToday, now, overdueTasks));
    }

    /// <summary>Own open leads: today's never called or due ones, or those with the next contact on another chosen day.</summary>
    private IQueryable<Lead> LeadsOf(GetMyDayQuery query, DateTimeOffset now)
    {
        var me = new UserId(query.UserId);
        var leads = store.Leads.AsNoTracking()
            .Where(x => x.OwnerUserId == me && x.Stage != LeadStage.Client && x.Stage != LeadStage.Closed);
        if (query.Date is { } day && day != LeadClock.KyivDate(now))
        {
            var (start, end) = (LeadClock.StartOf(day), LeadClock.StartOf(day.AddDays(1)));
            return leads.Where(x => x.NextContactAt >= start && x.NextContactAt < end);
        }
        var endOfToday = LeadClock.EndOfToday(now);
        return leads.Where(x => x.CallCount == 0 || x.NextContactAt < endOfToday);
    }
}
