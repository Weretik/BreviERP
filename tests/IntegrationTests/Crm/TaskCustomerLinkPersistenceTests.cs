using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Features.Tasks.Commands.LinkTasksToCustomers;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.Enums;
using Crm.Domain.Tasks.KeepinCrm;
using Crm.Domain.Tasks.ValueObjects;
using IntegrationTests.Crm.Support;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Crm;

/// <summary>Old tasks without a client are linked to the card their name means, once (CARD-001, правка 54).</summary>
[NonParallelizable]
public sealed class TaskCustomerLinkPersistenceTests : CrmDatabaseFixture
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 8, 0, 0, TimeSpan.Zero);
    private static readonly ManagerTaskPerson Person = new(new UserId(17), "Ольга");
    private readonly FakeCrmCustomers _customers = new();

    [Test]
    public async Task Only_a_task_that_means_one_client_is_linked_and_no_copy_appears()
    {
        var dairy = _customers.Add("ТОВ Оржицький молокозавод");
        _customers.Add("Двійник");
        _customers.Add("Двійник");
        await Save(Task("Подзвонити: ТОВ Оржицький молокозавод"), Task("Подзвонити: Двійник"), Task("Замовити нитки"));

        var first = await LinkAsync();
        var second = await LinkAsync();

        await using var db = Context();
        var tasks = await db.ManagerTasks.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        var events = await db.ManagerTaskEvents.CountAsync(x => x.Kind == ManagerTaskEventKind.CustomerLinked);
        Assert.Multiple(() =>
        {
            Assert.That((first.Linked, first.Unlinked.Count, second.Linked), Is.EqualTo((1, 2, 0)));
            Assert.That(tasks.Select(x => x.CustomerPublicId), Is.EqualTo(new Guid?[] { dairy, null, null }));
            Assert.That(events, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task A_linked_KeepinCRM_task_keeps_following_KeepinCRM_and_keeps_its_client()
    {
        var client = _customers.Add("ТОВ Вектум");
        var card = new ManagerTaskKeepinCard(new KeepinCrmTaskId(1), "Подзвонити: ТОВ Вектум", null, Person, Person,
            Now.AddDays(1), false, null, null, null, null);
        await Save(ManagerTask.ImportFromKeepinCrm(card, Now).Value);

        await LinkAsync();

        await using var db = Context();
        var task = await db.ManagerTasks.Include(x => x.Steps).SingleAsync();
        var outcome = task.RefreshFromKeepinCrm(card, Person, Now).Value;
        Assert.That((outcome, task.CustomerPublicId),
            Is.EqualTo((KeepinCrmRefreshOutcome.Unchanged, (Guid?)client)));
    }

    private static ManagerTask Task(string title) =>
        ManagerTask.Create(new ManagerTaskDraft(title, null, Person, Now.AddDays(1), false, null, null, []), Person, Now);

    private async System.Threading.Tasks.Task Save(params ManagerTask[] tasks)
    {
        await using var db = Context();
        db.ManagerTasks.AddRange(tasks);
        await db.SaveChangesAsync();
    }

    private async Task<LinkTasksToCustomersResponse> LinkAsync()
    {
        await using var db = Context();
        var result = await new LinkTasksToCustomersHandler(db, db, _customers, TimeProvider.System)
            .Handle(new LinkTasksToCustomersCommand(), CancellationToken.None);
        return result.Value;
    }
}
