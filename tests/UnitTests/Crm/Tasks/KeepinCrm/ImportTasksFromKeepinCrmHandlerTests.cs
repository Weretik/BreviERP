using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;
using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Tasks.Enums;
using Crm.Domain.Tasks.KeepinCrm;
using Crm.Domain.Tasks.ValueObjects;
using Microsoft.EntityFrameworkCore;
using static UnitTests.Crm.Tasks.KeepinCrm.KeepinCrmTaskImportHarness;

namespace UnitTests.Crm.Tasks.KeepinCrm;

/// <summary>«Оновити з KeepinCRM» on «Завдання менеджерам» (TSK-002 R-01–R-07).</summary>
public sealed class ImportTasksFromKeepinCrmHandlerTests
{
    private KeepinCrmTaskImportHarness _harness = null!;

    [SetUp]
    public void SetUp() => _harness = new KeepinCrmTaskImportHarness();

    [TearDown]
    public void TearDown() => _harness.Dispose();

    [Test]
    public async Task First_import_adds_tasks_linked_to_clients_and_leads_for_matched_managers()
    {
        var client = Guid.NewGuid();
        _harness.Customers.Links[100] = KeepinCrmTaskLink.Customer(client, "ТОВ Вектум");
        _harness.Leads.Links[200] = KeepinCrmTaskLink.Lead(new LeadId(5));
        _harness.KeepinCrmReturns(
            Task(1, clientId: 100, deal: "#725 - Замовлення з сайту", important: true,
                creator: new KeepinCrmPerson("  ігор   ПЕТРЕНКО ", null)),
            Task(2, clientId: 200, responsible: new KeepinCrmPerson("Ігор Петренко", "other@mail.test")),
            Task(3, clientId: 300, responsible: new KeepinCrmPerson("Невідомий", "nobody@mail.test")),
            Task(4, title: null));

        var result = await _harness.ImportAsync();

        Assert.That(result.IsSuccess, Is.True, string.Join(", ", result.Errors));
        Assert.That(Counts(result.Value), Is.EqualTo((4, 4, 0, 0, 0, 0, 1, 1, 1)));
        Assert.That(result.Value.Skipped, Is.Empty);
        await using var db = _harness.NewContext();
        var tasks = await db.ManagerTasks.OrderBy(x => x.KeepinCrmTaskId).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(tasks.Select(x => x.KeepinCrmTaskId!.Value.Value), Is.EqualTo(new long[] { 1, 2, 3, 4 }));
            Assert.That((tasks[0].CustomerPublicId, tasks[0].CustomerName, tasks[0].LeadId),
                Is.EqualTo(((Guid?)client, "ТОВ Вектум", (LeadId?)null)));
            Assert.That(tasks[0].Description, Is.EqualTo("Уточнити дату доставки\nУгода: #725 - Замовлення з сайту"));
            Assert.That((tasks[0].AssigneeUserId, tasks[0].AuthorUserId), Is.EqualTo((new UserId(17), new UserId(18))),
                "e-mail ignores case and spaces; the creator is matched by name");
            Assert.That((tasks[0].IsUrgent, tasks[0].DueAt), Is.EqualTo((true, Now.AddDays(1))));
            Assert.That((tasks[1].LeadId, tasks[1].CustomerPublicId), Is.EqualTo(((LeadId?)new LeadId(5), (Guid?)null)));
            Assert.That(tasks[1].AssigneeUserId, Is.EqualTo(new UserId(18)), "an unknown e-mail falls back to the name");
            Assert.That((tasks[2].AssigneeUserId, tasks[2].AssigneeName), Is.EqualTo((new UserId(1), "Директор")),
                "nobody matched: whoever pressed the button");
            Assert.That((tasks[2].CustomerPublicId, tasks[2].LeadId), Is.EqualTo(((Guid?)null, (LeadId?)null)));
            Assert.That(tasks[3].Title, Is.EqualTo("Завдання KeepinCRM #4"));
            Assert.That(tasks[3].AuthorUserId, Is.EqualTo(new UserId(1)));
            Assert.That(tasks.All(x => x.Status == ManagerTaskStatus.New), Is.True);
            Assert.That(_harness.Customers.Calls.Single(), Is.EquivalentTo(new long[] { 100, 200, 300 }), "one batched lookup");
            Assert.That(_harness.Leads.Calls.Single(), Is.EquivalentTo(new long[] { 200, 300 }), "only ids that are no client");
            Assert.That(_harness.Staff.ListCalls, Is.EqualTo(1));
            Assert.That(_harness.Lock.Released, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task A_repeat_adds_nothing_and_writes_nothing()
    {
        _harness.KeepinCrmReturns(Task(1), Task(2));
        await _harness.ImportAsync();
        await using var before = _harness.NewContext();
        var stamps = await before.ManagerTasks.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.UpdatedAt, x.Version));
        _harness.Time.Advance(TimeSpan.FromHours(1));

        var result = await _harness.ImportAsync();

        await using var after = _harness.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That((result.Value.Added, result.Value.Updated, result.Value.Unchanged), Is.EqualTo((0, 0, 2)));
            Assert.That(after.ManagerTasks.AsNoTracking().ToDictionary(x => x.Id, x => (x.UpdatedAt, x.Version)),
                Is.EqualTo(stamps));
            Assert.That(after.ManagerTaskEvents.Count(), Is.EqualTo(2), "only the two «Створено» rows");
        });
    }

    [Test]
    public async Task A_task_changed_in_KeepinCRM_is_updated_and_one_changed_in_Brevi_is_kept()
    {
        _harness.KeepinCrmReturns(Task(1), Task(2), Task(3));
        await _harness.ImportAsync();
        await using (var brevi = _harness.NewContext())
        {
            var task = await brevi.ManagerTasks.SingleAsync(x => x.KeepinCrmTaskId == new KeepinCrmTaskId(2));
            task.ChangeStatus(ManagerTaskStatus.InProgress, new ManagerTaskPerson(new UserId(17), "Олена Коваль"), Now);
            await brevi.SaveChangesAsync();
        }

        _harness.Time.Advance(TimeSpan.FromHours(1));
        _harness.KeepinCrmReturns(Task(1, title: "Нова назва", completed: Now), Task(2, title: "Нова назва"), Task(3),
            Task(4));

        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        var tasks = await db.ManagerTasks.AsNoTracking().OrderBy(x => x.KeepinCrmTaskId).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(Counts(result.Value), Is.EqualTo((4, 1, 1, 1, 1, 0, 0, 0, 0)));
            Assert.That((tasks[0].Title, tasks[0].Status, tasks[0].Version), Is.EqualTo(("Нова назва", ManagerTaskStatus.Done, 2)));
            Assert.That(tasks[0].UpdatedAt, Is.EqualTo(Now.AddHours(1)));
            Assert.That((tasks[1].Title, tasks[1].Status), Is.EqualTo(("Зателефонувати клієнту", ManagerTaskStatus.InProgress)));
        });
    }

    [Test]
    public async Task Completed_tasks_older_than_90_days_are_skipped_and_newer_ones_are_done()
    {
        _harness.KeepinCrmReturns(Task(1, completed: Now.AddDays(-91)), Task(2, completed: Now.AddDays(-89)), Task(3));

        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        var tasks = await db.ManagerTasks.AsNoTracking().OrderBy(x => x.KeepinCrmTaskId).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That((result.Value.Received, result.Value.Added, result.Value.OldCompletedSkipped), Is.EqualTo((3, 2, 1)));
            Assert.That(tasks.Select(x => x.KeepinCrmTaskId!.Value.Value), Is.EqualTo(new long[] { 2, 3 }));
            Assert.That((tasks[0].Status, tasks[0].CompletedAt), Is.EqualTo((ManagerTaskStatus.Done, (DateTimeOffset?)Now.AddDays(-89))));
        });
    }

    [Test]
    public async Task A_task_Brevi_refuses_is_skipped_and_reported_and_the_rest_is_saved()
    {
        _harness.KeepinCrmReturns(Task(1), Task(2));
        await _harness.ImportAsync();
        _harness.KeepinCrmReturns(Task(1) with { DeadlineAt = default(DateTimeOffset) }, Task(2, title: "Нова назва"),
            Task(3) with { DeadlineAt = default(DateTimeOffset) }, Task(4));

        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        var tasks = await db.ManagerTasks.AsNoTracking().OrderBy(x => x.KeepinCrmTaskId).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True, string.Join(", ", result.Errors));
            Assert.That((result.Value.Added, result.Value.Updated, result.Value.Unchanged), Is.EqualTo((1, 1, 0)));
            Assert.That(result.Value.Skipped, Has.Count.EqualTo(2));
            Assert.That(result.Value.Skipped[0], Does.StartWith("#1: "));
            Assert.That(result.Value.Skipped[1], Does.StartWith("#3: "));
            Assert.That(tasks.Select(x => x.KeepinCrmTaskId!.Value.Value), Is.EqualTo(new long[] { 1, 2, 4 }));
            Assert.That((tasks[0].DueAt, tasks[1].Title), Is.EqualTo((Now.AddDays(1), "Нова назва")), "task 1 kept as it was");
        });
    }

    [Test]
    public async Task A_task_listed_twice_is_one_task()
    {
        _harness.KeepinCrmReturns(Task(1, title: "Стара"), Task(1, title: "Нова"));

        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That((result.Value.Received, result.Value.Added), Is.EqualTo((1, 1)));
            Assert.That(db.ManagerTasks.Single().Title, Is.EqualTo("Нова"));
        });
    }

    [Test]
    public async Task Unavailable_KeepinCRM_changes_nothing()
    {
        _harness.KeepinCrmReturns(Task(1));
        await _harness.ImportAsync();
        _harness.Source.Answer = KeepinCrmTasksResult.Unavailable("KeepinCRM недоступний. Дані в Brevi не змінено.");

        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.Unavailable));
            Assert.That(result.Errors, Is.EqualTo(new[] { "KeepinCRM недоступний. Дані в Brevi не змінено." }));
            Assert.That(db.ManagerTasks.Count(), Is.EqualTo(1));
            Assert.That(_harness.Customers.Calls.Concat(_harness.Leads.Calls), Is.Empty, "nothing more is read");
        });
    }

    [Test]
    public async Task A_second_import_while_one_runs_is_refused_before_reading_KeepinCRM()
    {
        _harness.Lock.HeldElsewhere = true;

        var result = await _harness.ImportAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(result.Errors, Is.EqualTo(new[] { ImportTasksFromKeepinCrmHandler.AlreadyRunning }));
            Assert.That(_harness.Source.Calls, Is.Zero);
        });
    }

    [Test]
    public async Task An_unknown_user_cannot_import()
    {
        _harness.KeepinCrmReturns(Task(1));

        var result = await _harness.ImportAsync(userId: 999);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.Forbidden));
            Assert.That(_harness.Source.Calls, Is.Zero);
        });
    }

    private static (int, int, int, int, int, int, int, int, int) Counts(ImportTasksFromKeepinCrmResponse r) =>
        (r.Received, r.Added, r.Updated, r.Unchanged, r.ChangedInBrevi, r.OldCompletedSkipped, r.AssigneeNotFound,
            r.LinkedToCustomer, r.LinkedToLead);

    [Test]
    public void The_command_needs_a_signed_in_user()
    {
        var validator = new ImportTasksFromKeepinCrmValidator();

        Assert.Multiple(() =>
        {
            Assert.That(validator.Validate(new ImportTasksFromKeepinCrmCommand(1)).IsValid, Is.True);
            Assert.That(validator.Validate(new ImportTasksFromKeepinCrmCommand(0)).Errors.Single().ErrorMessage,
                Is.EqualTo("Не вдалося визначити користувача."));
        });
    }
}
