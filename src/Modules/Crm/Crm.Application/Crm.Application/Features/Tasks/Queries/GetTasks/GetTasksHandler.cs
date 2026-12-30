using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Tasks;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Tasks.Shared;
using Crm.Application.Features.Tasks.Shared.Mapping;
using Crm.Application.Features.Tasks.Shared.Persistence;
using Crm.Application.Abstractions.Customers;
using Crm.Application.Abstractions.Tasks;
using Crm.Domain.Tasks.Enums;

namespace Crm.Application.Features.Tasks.Queries.GetTasks;

public sealed class GetTasksHandler(ITaskStore store, ICrmCustomerReader customers, TimeProvider clock)
    : IQueryHandler<GetTasksQuery, Result<TaskPageResponse>>
{
    public async ValueTask<Result<TaskPageResponse>> Handle(GetTasksQuery query, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var filter = string.IsNullOrEmpty(query.Filter) ? TaskListFilter.Open : Enum.Parse<TaskListFilter>(query.Filter);
        var tasks = Filter(store.Visible(query.Actor, query.AssigneeUserId), filter, now);
        if (query.CustomerPublicId is { } customer)
        {
            // CARD-001 R-04: also the tasks of clients merged into the card (правка 19.12 п.54).
            var ids = (await customers.FindLinkedPublicIdsAsync(customer, cancellationToken))
                .Select(x => (Guid?)x).ToList();
            // LEAD-003 R-09: and the tasks of the leads that became this client; they keep their lead.
            var leads = store.TaskLeads.Where(x => ids.Contains(x.ConvertedCustomerPublicId));
            tasks = tasks.Where(x => ids.Contains(x.CustomerPublicId) || leads.Any(l => l.Id == x.LeadId));
        }
        if (query.LeadId is { } lead) tasks = tasks.Where(x => x.LeadId == new LeadId(lead));
        if (query.From is { } from)
        {
            var start = LeadClock.StartOf(from);
            tasks = tasks.Where(x => x.CreatedAt >= start);
        }
        if (query.To is { } to)
        {
            var end = LeadClock.StartOf(to.AddDays(1));
            tasks = tasks.Where(x => x.CreatedAt < end);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var number = TaskNumberSearch.Parse(query.Search.Trim().ToLower());
            tasks = tasks.WhereEveryWord(query.Search, pattern => x => x.Id == new ManagerTaskId(number) || EF.Functions.Like(EF.Property<string>(x, SearchWords.Column), pattern, SearchWords.Escape));
        }

        var total = await tasks.CountAsync(cancellationToken);
        var ordered = filter == TaskListFilter.Done
            ? tasks.OrderByDescending(x => x.CompletedAt).ThenByDescending(x => x.Id)
            : tasks.OrderBy(x => x.Status == ManagerTaskStatus.Done)
                .ThenBy(x => x.DueAt >= now)
                .ThenByDescending(x => x.IsUrgent)
                .ThenBy(x => x.DueAt)
                .ThenBy(x => x.Id);
        var rows = await ordered.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .ToSummaries(store.TaskLeads, now).ToListAsync(cancellationToken);
        return Result.Success(new TaskPageResponse(rows.Select(x => x.Complete(now)).ToArray(), query.Page,
            query.PageSize, total));
    }

    private static IQueryable<ManagerTask> Filter(IQueryable<ManagerTask> tasks, TaskListFilter filter,
        DateTimeOffset now) =>
        filter switch
        {
            TaskListFilter.Overdue => tasks.Where(x => x.Status != ManagerTaskStatus.Done && x.DueAt < now),
            TaskListFilter.Urgent => tasks.Where(x => x.Status != ManagerTaskStatus.Done && x.IsUrgent),
            TaskListFilter.New => tasks.Where(x => x.Status == ManagerTaskStatus.New),
            TaskListFilter.InProgress => tasks.Where(x => x.Status == ManagerTaskStatus.InProgress),
            TaskListFilter.Done => tasks.Where(x => x.Status == ManagerTaskStatus.Done),
            TaskListFilter.All => tasks,
            _ => tasks.Where(x => x.Status != ManagerTaskStatus.Done),
        };
}
