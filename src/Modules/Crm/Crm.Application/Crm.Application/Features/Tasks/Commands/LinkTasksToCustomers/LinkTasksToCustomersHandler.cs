using Crm.Application.Abstractions.Customers;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Features.Tasks.Shared.Persistence;
using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.Enums;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Application.Features.Tasks.Commands.LinkTasksToCustomers;

public sealed class LinkTasksToCustomersHandler(ITaskStore store, ILeadStore leads, ICrmCustomerReader customers,
    TimeProvider clock)
    : ICommandHandler<LinkTasksToCustomersCommand, Result<LinkTasksToCustomersResponse>>
{
    public const string Concurrent = "Завдання змінилися під час прив'язки клієнтів.";

    public async ValueTask<Result<LinkTasksToCustomersResponse>> Handle(LinkTasksToCustomersCommand command,
        CancellationToken cancellationToken)
    {
        // Read apart from the tasks: the history query is untracked, and inside one query that would untrack them too.
        var linkedBefore = await store.ManagerTaskEvents
            .Where(x => x.Kind == ManagerTaskEventKind.CustomerLinked)
            .Select(x => x.TaskId).Distinct()
            .ToListAsync(cancellationToken);
        var tasks = await store.ManagerTasks
            .Where(x => x.CustomerPublicId == null && !linkedBefore.Contains(x.Id))
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);
        if (tasks.Count == 0) return Result.Success(new LinkTasksToCustomersResponse(0, []));

        var leadIds = tasks.Select(x => x.LeadId).OfType<LeadId>().Distinct().ToList();
        var companies = await leads.Leads.AsNoTracking()
            .Where(x => leadIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Company, cancellationToken);
        var names = tasks.ToDictionary(x => x.Id, x =>
            x.LeadId is { } id && companies.TryGetValue(id, out var company) ? [company] : TitleNames(x.Title));
        var byName = await customers.FindActiveByNamesAsync(names.Values.SelectMany(x => x).Distinct().ToList(),
            cancellationToken);

        var now = clock.GetUtcNow();
        var unlinked = new List<long>();
        foreach (var task in tasks)
        {
            if (OnlyOne(names[task.Id], byName) is { } customer)
                task.LinkCustomer(new ManagerTaskCustomer(customer.Ids.PublicId, customer.Name), now);
            else unlinked.Add(task.Id.Value);
        }

        var linked = tasks.Count - unlinked.Count;
        if (linked > 0 && !await store.TrySaveAsync(cancellationToken)) return Result.Conflict(Concurrent);
        return Result.Success(new LinkTasksToCustomersResponse(linked, unlinked));
    }

    private static List<string> TitleNames(string title)
    {
        var colon = title.IndexOf(':', StringComparison.Ordinal);
        return colon < 0 ? [title] : [title, title[(colon + 1)..].Trim()];
    }

    /// <summary>Null when the names mean no client or more than one.</summary>
    private static CrmCustomer? OnlyOne(IEnumerable<string> names, IReadOnlyDictionary<string, CrmCustomer> byName) =>
        names.Select(x => byName.GetValueOrDefault(x)).OfType<CrmCustomer>().DistinctBy(x => x.Ids.PublicId)
            .Take(2).ToList() is [var only] ? only : null;
}
