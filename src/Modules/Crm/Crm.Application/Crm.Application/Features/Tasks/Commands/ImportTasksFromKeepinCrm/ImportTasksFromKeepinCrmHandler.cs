using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;
using Crm.Application.Features.Tasks.Shared.Access;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.KeepinCrm;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm;

/// <summary>
/// Upserts manager tasks from KeepinCRM by task id (TSK-002 R-01–R-07): one import at a time under an advisory lock,
/// every page read before anything is written, existing tasks, client links and staff loaded in one batch each, one
/// SaveChanges. A repeat adds nothing; a task changed in Brevi is left alone; an unreadable KeepinCRM changes nothing.
/// </summary>
public sealed class ImportTasksFromKeepinCrmHandler(
    IKeepinCrmTaskImportLock importLock,
    IKeepinCrmTaskSource source,
    IKeepinCrmTaskLinks links,
    ITaskStaffReader staff,
    ITaskStore store,
    TimeProvider time)
    : ICommandHandler<ImportTasksFromKeepinCrmCommand, Result<ImportTasksFromKeepinCrmResponse>>
{
    public const string AlreadyRunning = "Імпорт завдань з KeepinCRM уже виконується. Спробуйте за кілька хвилин.";
    public const string Concurrent = "Завдання змінилися під час імпорту. Запустіть імпорт ще раз.";

    /// <summary>Completed tasks older than this are history KeepinCRM keeps; Brevi does not need them (R-02).</summary>
    public static readonly TimeSpan CompletedWindow = TimeSpan.FromDays(90);

    public async ValueTask<Result<ImportTasksFromKeepinCrmResponse>> Handle(ImportTasksFromKeepinCrmCommand command,
        CancellationToken cancellationToken)
    {
        await using var held = await importLock.TryAcquireAsync(cancellationToken);
        if (held is null) return Result.Conflict(AlreadyRunning);

        var importer = await staff.FindAsync(command.UserId, cancellationToken);
        if (importer is null) return Result.Forbidden(TaskMessages.ActorUnknown);
        var by = new ManagerTaskPerson(new UserId(importer.UserId), importer.Name);

        var read = await source.GetAllAsync(cancellationToken);
        if (!read.IsAvailable) return Result.Unavailable(read.Failure!);

        var now = time.GetUtcNow();
        var received = read.Tasks.GroupBy(x => x.Id).Select(x => x.Last()).ToList();
        var tasks = received.Where(x => x.CompletedAt is null || x.CompletedAt >= now - CompletedWindow).ToList();
        var clientIds = tasks.Select(x => x.ClientId).OfType<long>().Distinct().ToList();
        var found = clientIds.Count == 0
            ? new Dictionary<long, KeepinCrmTaskLink>()
            : await links.FindAsync(clientIds, cancellationToken);
        var people = new KeepinCrmStaffMatcher(await staff.ListAssigneesAsync(cancellationToken));
        var ids = tasks.Select(x => (long?)x.Id).ToList();
        var existing = await store.ManagerTasks.Where(x => ids.Contains(x.KeepinCrmTaskId))
            .ToDictionaryAsync(x => x.KeepinCrmTaskId!.Value, cancellationToken);

        int added = 0, updated = 0, unchanged = 0, changedInBrevi = 0, assigneeNotFound = 0, toCustomer = 0, toLead = 0;
        foreach (var task in tasks)
        {
            var assignee = people.Find(task.Responsible);
            if (assignee is null) assigneeNotFound++;
            var link = task.ClientId is { } clientId ? found.GetValueOrDefault(clientId) : null;
            if (link?.CustomerPublicId is not null) toCustomer++;
            else if (link?.LeadId is not null) toLead++;
            var card = KeepinCrmTaskMapper.Map(task, assignee ?? by, people.Find(task.Creator) ?? by, link, now);

            if (existing.GetValueOrDefault(task.Id) is not { } saved)
            {
                // The mapper keeps every field within the limits, so a refusal here is a bug, not bad data.
                store.ManagerTasks.Add(ManagerTask.ImportFromKeepinCrm(card, now).Value);
                added++;
                continue;
            }

            switch (saved.RefreshFromKeepinCrm(card, by, now).Value)
            {
                case KeepinCrmRefreshOutcome.Updated: updated++; break;
                case KeepinCrmRefreshOutcome.ChangedInBrevi: changedInBrevi++; break;
                default: unchanged++; break;
            }
        }

        if (added + updated > 0)
        {
            try
            {
                await store.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.IsRace())
            {
                return Result.Conflict(Concurrent);
            }
        }

        return Result.Success(new ImportTasksFromKeepinCrmResponse(received.Count, added, updated, unchanged,
            changedInBrevi, received.Count - tasks.Count, assigneeNotFound, toCustomer, toLead));
    }
}
