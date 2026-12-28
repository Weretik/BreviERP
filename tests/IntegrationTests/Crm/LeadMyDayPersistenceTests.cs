using BuildingBlocks.Infrastructure.KeepinCrm;
using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Features.Leads.Commands.AssignLeadOwner;
using Crm.Application.Features.Leads.Commands.CreateLead;
using Crm.Application.Features.Leads.Commands.SyncLeads;
using Crm.Application.Features.Leads.Queries.GetLeads;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;
using Crm.Application.Features.Leads.Shared.Sync;
using Crm.Application.Features.MyDay.Commands.CreateOwnTask;
using Crm.Application.Features.MyDay.Queries.GetMyDay;
using Crm.Application.Features.Tasks.Queries.GetTasks;
using Crm.Application.Features.Tasks.Shared;
using Crm.Application.Features.Tasks.Shared.Access;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.ValueObjects;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.Enums;
using Crm.Domain.Tasks.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace IntegrationTests.Crm;

/// <summary>
/// The «Мій день» and «Ліди» split over the real crm schema (LEAD-001 R-13…R-19, SC-08…SC-12): owner rules, manual
/// leads with a request key, the KeepinCRM import, «Мій день» and own tasks.
/// </summary>
[NonParallelizable]
public sealed class LeadMyDayPersistenceTests : CrmDatabaseFixture
{
    private static readonly LeadActor Anastasia = new(17, false);
    private static readonly LeadActor Vadym = new(18, false);
    private static readonly LeadActor Director = new(1, true);

    private readonly Staff _staff = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero));
    private readonly Keepin _keepin = new();
    private readonly Sheet _sheet = new();

    private DateTimeOffset Now => _clock.GetUtcNow();

    private async Task<Result<LeadDetailResponse>> Create(LeadActor actor, string company, Guid? requestId = null,
        bool takeForMe = false, string phone = "+380501112233")
    {
        await using var db = Context();
        return await new CreateLeadHandler(db, _staff, _clock).Handle(new CreateLeadCommand(actor,
            new CreateLeadInput(requestId ?? Guid.NewGuid(), company, phone, null, "Київ", null, null, "Коментар", takeForMe)),
            default);
    }

    private async Task<Result<LeadDetailResponse>> Assign(LeadActor actor, long id, int? owner)
    {
        await using var db = Context();
        var version = await db.Leads.Where(x => x.Id == new LeadId(id)).Select(x => x.Version).SingleAsync();
        return await new AssignLeadOwnerHandler(db, _staff, _clock).Handle(
            new AssignLeadOwnerCommand(actor, id, new AssignLeadOwnerInput(owner, version)), default);
    }

    private async Task<Result<LeadSyncResponse>> SyncBoth()
    {
        await using var db = Context();
        var sheet = new LeadSheetSync(db, _sheet, _clock, NullLogger<LeadSheetSync>.Instance);
        var keepin = new LeadKeepinImport(db, _keepin, new KeepinCrmReadLock(Connection), _clock,
            NullLogger<LeadKeepinImport>.Instance);
        return await new SyncLeadsHandler(sheet, keepin, _clock).Handle(new SyncLeadsCommand(), default);
    }

    [Test]
    public async Task OwnerRulesForManagersAndAdmin()
    {
        // SC-08
        var free = (await Create(Director, "Вільний")).Value;
        var hers = (await Create(Anastasia, "Її", takeForMe: true)).Value;
        await using (var db = Context())
        {
            var lead = await db.Leads.SingleAsync(x => x.Id == new LeadId(hers.Id));
            db.ManagerTasks.Add(ManagerTask.ForLeadCall(lead.Id,
                new ManagerTaskDraft("Подзвонити: Її", null, new ManagerTaskPerson(new UserId(17), "Анастасія"), Now, false, null, null, []),
                new ManagerTaskPerson(new UserId(17), "Анастасія"), Now));
            await db.SaveChangesAsync();
        }

        var taken = await Assign(Vadym, free.Id, 18);
        var notHis = await Assign(Vadym, hers.Id, 18);
        var forOther = await Assign(Vadym, (await Create(Director, "Третій")).Value.Id, 17);
        var moved = await Assign(Director, hers.Id, 18);
        var freed = await Assign(Director, hers.Id, null);
        await using var staleDb = Context();
        var stale = await new AssignLeadOwnerHandler(staleDb, _staff, _clock).Handle(
            new AssignLeadOwnerCommand(Director, hers.Id, new AssignLeadOwnerInput(18, 1)), default);

        await using var check = Context();
        Assert.Multiple(() =>
        {
            Assert.That(taken.Value.Owner?.UserId, Is.EqualTo(18));
            Assert.That(notHis.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(notHis.Errors.Single(), Does.Contain("Анастасія"));
            Assert.That(forOther.Status, Is.EqualTo(ResultStatus.Forbidden));
            Assert.That(moved.Value.Owner?.Name, Is.EqualTo("Вадим"));
            Assert.That(check.ManagerTasks.Count(), Is.EqualTo(0), "the former owner's call task is deleted");
            Assert.That(freed.Value.Owner, Is.Null);
            Assert.That(stale.Status, Is.EqualTo(ResultStatus.Conflict));
        });
    }

    [Test]
    public async Task ManualLeadIsIdempotentAndRefusesADuplicateCompany()
    {
        // SC-09
        await Create(Anastasia, "ТОВ Ромашка");
        var request = Guid.NewGuid();

        var duplicate = await Create(Anastasia, "тов «ромашка»");
        var first = await Create(Anastasia, "Сокіл", request, takeForMe: true);
        var repeat = await Create(Anastasia, "Сокіл", request, takeForMe: true);
        var other = await Create(Anastasia, "Сокіл 2", request);

        await using var db = Context();
        Assert.Multiple(() =>
        {
            Assert.That(duplicate.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(duplicate.Errors.Single(), Is.EqualTo("Лід «ТОВ Ромашка» уже є."));
            Assert.That(first.Status, Is.EqualTo(ResultStatus.Created));
            Assert.That((first.Value.Source, first.Value.SourceId, first.Value.Owner?.UserId, first.Value.Note),
                Is.EqualTo(("Manual", (int?)null, (int?)17, "Коментар")));
            Assert.That(repeat.Status, Is.EqualTo(ResultStatus.Ok));
            Assert.That(repeat.Value.Id, Is.EqualTo(first.Value.Id));
            Assert.That(other.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(db.Leads.Count(), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task KeepinLeadsAreCreatedOrLinkedOnceAndAFailureDoesNotStopTheSheet()
    {
        // SC-10
        _sheet.Rows = [["ID", "Предприятие", "Регион"], ["7", "ТОВ Вектор", "Київ"]];
        _keepin.Cards =
        [
            new LeadKeepinCard(501, "тов вектор", "Ігор", "+380671234567", "a@vector.ua", "Одеса", null),
            new LeadKeepinCard(502, "Нова компанія", null, "0501112233", null, "Львів", "З сайту"),
        ];

        var first = (await SyncBoth()).Value;
        var second = (await SyncBoth()).Value;
        _keepin.Fails = true;
        var failed = await SyncBoth();

        await using var db = Context();
        var leads = await db.Leads.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        var page = (await new GetLeadsHandler(db, _clock).Handle(
            new GetLeadsQuery(Anastasia, null, null, null, null, 1, 25, "KeepinCrm"), default)).Value;
        Assert.Multiple(() =>
        {
            Assert.That((first.Added, first.Keepin!.Added, first.Keepin.Linked), Is.EqualTo((1, 1, 1)));
            Assert.That((second.Updated, second.Keepin!.Added, second.Keepin.Linked, second.Keepin.Updated),
                Is.EqualTo((0, 0, 0, 0)));
            Assert.That(failed.IsSuccess, Is.True, "the sheet half succeeded");
            Assert.That(failed.Value.Keepin!.Error, Is.EqualTo("KeepinCRM недоступний."));
            Assert.That(leads.Select(x => (x.Source, x.KeepinCrmClientId)), Is.EqualTo(new[]
            {
                (LeadSource.Sheet, (long?)501), (LeadSource.KeepinCrm, (long?)502),
            }));
            Assert.That(leads[0].Region, Is.EqualTo("Київ"), "the sheet value stays");
            Assert.That(page.Items.Select(x => (x.Company, x.Source, x.Contacts)),
                Is.EqualTo(new[] { ("Нова компанія", "KeepinCrm", "0501112233") }));
            Assert.That(db.LeadSyncStates.Single(x => x.Id == new LeadSyncStateId("keepin-leads")).Error,
                Is.EqualTo("KeepinCRM недоступний."));
        });
    }

    [Test]
    public async Task MyDayListsOwnLeadsAndTasksWithGroupsAndOwnTasks()
    {
        // SC-11, SC-12
        var fresh = (await Create(Vadym, "Новий", takeForMe: true)).Value;
        var overdue = (await Create(Vadym, "Прострочений", takeForMe: true)).Value;
        var tomorrow = (await Create(Vadym, "Завтра", takeForMe: true)).Value;
        await Create(Anastasia, "Чужий", takeForMe: true);
        await using (var db = Context())
        {
            var result = LeadCallResult.Create("Передзвонити", LeadOutcome.Callback, null, 100);
            db.LeadCallResults.Add(result);
            var vadym = new LeadPerson(new UserId(18), "Вадим");
            (await db.Leads.Include(x => x.Calls).SingleAsync(x => x.Id == new LeadId(overdue.Id)))
                .RecordCall(vadym, result, "Просили після обіду", Now.AddHours(-1), Now.AddDays(-1));
            (await db.Leads.Include(x => x.Calls).SingleAsync(x => x.Id == new LeadId(tomorrow.Id)))
                .RecordCall(vadym, result, null, Now.AddDays(1), Now.AddHours(-2));

            var self = new ManagerTaskPerson(new UserId(18), "Вадим");
            var director = new ManagerTaskPerson(new UserId(1), "Директор");
            db.ManagerTasks.Add(ManagerTask.Create(Draft("Від директора", self, Now.AddHours(-3), false), director, Now));
            var lead = await db.Leads.SingleAsync(x => x.Id == new LeadId(tomorrow.Id));
            db.ManagerTasks.Add(ManagerTask.ForLeadCall(lead.Id, Draft("Подзвонити: Завтра", self, Now.AddDays(6), true), self, Now));
            db.ManagerTasks.Add(ManagerTask.Create(Draft("Наступного тижня", self, Now.AddDays(6), false), director, Now));
            var done = ManagerTask.Create(Draft("Зроблене", self, Now, false), director, Now);
            done.ChangeStatus(ManagerTaskStatus.Done, self, Now);
            db.ManagerTasks.Add(done);
            await db.SaveChangesAsync();
        }

        await using var ownDb = Context();
        var own = await new CreateOwnTaskHandler(ownDb, _staff, new IntegrationTests.Crm.Support.FakeCrmCustomers(), _clock).Handle(
            new CreateOwnTaskCommand(18, new CreateOwnTaskInput("Підготувати КП", Now.AddHours(2), null)), default);
        await using var dayDb = Context();
        var day = (await new GetMyDayHandler(dayDb, _clock).Handle(new GetMyDayQuery(18), default)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(own.Status, Is.EqualTo(ResultStatus.Created));
            Assert.That((own.Value.Author.UserId, own.Value.Assignee.UserId), Is.EqualTo((18, 18)));
            Assert.That(day.Leads.Select(x => x.Id), Is.EqualTo(new[] { overdue.Id, fresh.Id }));
            Assert.That(day.Leads[0].LastComment, Is.EqualTo("Просили після обіду"));
            Assert.That(day.Leads[0].LastOutcome, Is.EqualTo("Callback"));
            Assert.That(day.Tasks.Select(x => (x.Title, x.Group)), Is.EqualTo(new[]
            {
                ("Від директора", MyDayTaskGroup.FromManager),
                ("Подзвонити: Завтра", MyDayTaskGroup.Crm),
                ("Підготувати КП", MyDayTaskGroup.Own),
            }));
            Assert.That((day.Overdue, day.FreeLeads, day.CallsToday), Is.EqualTo((2, 0, 1)), "one call since the Kyiv midnight");
        });
    }

    [Test]
    public async Task MyDayOfAChosenDateListsThatDayAndKeepsOverdueApart()
    {
        // SC-13
        var today = new DateOnly(2026, 12, 9);
        var lead = (await Create(Vadym, "Планує завтра", takeForMe: true)).Value;
        await using (var db = Context())
        {
            var self = new ManagerTaskPerson(new UserId(18), "Вадим");
            db.ManagerTasks.AddRange(
                ManagerTask.Create(Draft("Вчорашнє", self, Now.AddDays(-1), false), self, Now),
                ManagerTask.Create(Draft("Вранці", self, Now.AddHours(-1), false), self, Now),
                ManagerTask.Create(Draft("Увечері", self, Now.AddHours(6), false), self, Now),
                ManagerTask.Create(Draft("Північ у Києві", self, new DateTimeOffset(2026, 12, 9, 22, 0, 0, TimeSpan.Zero), true), self, Now));
            var done = ManagerTask.Create(Draft("Зроблене", self, Now.AddHours(-2), false), self, Now);
            done.ChangeStatus(ManagerTaskStatus.Done, self, Now);
            db.ManagerTasks.Add(done);
            var result = LeadCallResult.Create("Передзвонити", LeadOutcome.Callback, null, 101);
            db.LeadCallResults.Add(result);
            (await db.Leads.Include(x => x.Calls).SingleAsync(x => x.Id == new LeadId(lead.Id)))
                .RecordCall(new LeadPerson(new UserId(18), "Вадим"), result, null, Now.AddDays(1), Now);
            await db.SaveChangesAsync();
        }

        var chosen = await Day(today);
        var next = await Day(today.AddDays(1));
        var past = await Day(today.AddDays(-1));

        Assert.Multiple(() =>
        {
            Assert.That(chosen.Tasks.Select(x => x.Title), Is.EqualTo(new[] { "Вранці", "Увечері", "Зроблене" }));
            Assert.That(chosen.Tasks.Select(x => (x.Lane, x.IsOverdue)),
                Is.EqualTo(new[] { ("Overdue", true), ("Active", false), ("Done", false) }), "a done task is never overdue");
            Assert.That(chosen.OverdueTasks.Select(x => x.Title), Is.EqualTo(new[] { "Вчорашнє" }));
            Assert.That((chosen.Overdue, chosen.Leads.Count), Is.EqualTo((2, 0)));
            Assert.That(next.Tasks.Select(x => x.Title), Is.EqualTo(new[] { "Північ у Києві" }), "Kyiv days");
            Assert.That(next.OverdueTasks.Select(x => x.Title), Is.EqualTo(new[] { "Вчорашнє", "Вранці" }));
            Assert.That(next.Leads.Select(x => x.Company), Is.EqualTo(new[] { "Планує завтра" }));
            Assert.That(past.Tasks.Select(x => x.Title), Is.EqualTo(new[] { "Вчорашнє" }));
            Assert.That(past.OverdueTasks.Select(x => x.Title), Is.EqualTo(new[] { "Вранці" }));
        });
    }

    [Test]
    public async Task ATaskGivenFromALeadCardIsOneTaskAndOutlivesItsCallsAndOwner()
    {
        // SC-14
        var lead = (await Create(Vadym, "Агро", takeForMe: true)).Value;
        var customers = new IntegrationTests.Crm.Support.FakeCrmCustomers();
        await using var ownDb = Context();
        var own = (await new CreateOwnTaskHandler(ownDb, _staff, customers, _clock).Handle(new CreateOwnTaskCommand(18,
            new CreateOwnTaskInput("Подзвонити", Now.AddHours(2), null, LeadId: lead.Id)), default)).Value;
        await using var noLeadDb = Context();
        var noLead = await new CreateOwnTaskHandler(noLeadDb, _staff, customers, _clock).Handle(new CreateOwnTaskCommand(18,
            new CreateOwnTaskInput("Подзвонити", Now.AddHours(2), null, LeadId: 999)), default);
        await using (var db = Context())
        {
            var person = new ManagerTaskPerson(new UserId(18), "Вадим");
            db.ManagerTasks.Add(ManagerTask.ForLeadCall(new LeadId(lead.Id), Draft("Подзвонити: Агро", person, Now, false), person, Now));
            await db.SaveChangesAsync();
        }
        var onCard = await LeadTasks(lead.Id);
        var day = await Day(new DateOnly(2026, 12, 9));

        await Assign(Director, lead.Id, 17);
        var afterOwner = await LeadTasks(lead.Id);

        Assert.Multiple(() =>
        {
            Assert.That((own.LeadId, own.LeadCompany), Is.EqualTo(((long?)lead.Id, "Агро")));
            Assert.That(noLead.ValidationErrors.Single().ErrorMessage, Is.EqualTo("Ліда не знайдено."));
            Assert.That(onCard.Items.Select(x => (x.Title, x.LeadCompany)),
                Is.EqualTo(new[] { ("Подзвонити: Агро", "Агро"), ("Подзвонити", "Агро") }));
            Assert.That(day.Tasks.Single(x => x.Id == own.Id).LeadCompany, Is.EqualTo("Агро"));
            Assert.That(afterOwner.Items.Select(x => x.Id), Is.EqualTo(new[] { own.Id }), "only the call task is deleted");
        });
    }

    private async Task<MyDayResponse> Day(DateOnly date)
    {
        await using var db = Context();
        return (await new GetMyDayHandler(db, _clock).Handle(new GetMyDayQuery(18, date), default)).Value;
    }

    private async Task<TaskPageResponse> LeadTasks(long leadId)
    {
        await using var db = Context();
        return (await new GetTasksHandler(db, new IntegrationTests.Crm.Support.FakeCrmCustomers(), _clock).Handle(
            new GetTasksQuery(new TaskActor(1, true), null, "All", null, LeadId: leadId), default)).Value;
    }

    private static ManagerTaskDraft Draft(string title, ManagerTaskPerson assignee, DateTimeOffset due, bool urgent) =>
        new(title, null, assignee, due, urgent, null, null, []);

    private sealed class Keepin : IKeepinCrmLeadSource
    {
        public IReadOnlyList<LeadKeepinCard> Cards { get; set; } = [];
        public bool Fails { get; set; }

        public Task<IReadOnlyList<LeadKeepinCard>> GetAllAsync(CancellationToken cancellationToken) =>
            Fails ? throw new KeepinCrmLeadsUnavailableException("KeepinCRM недоступний.") : Task.FromResult(Cards);
    }

    private sealed class Sheet : ILeadSheetReader
    {
        public IReadOnlyList<IReadOnlyList<string?>> Rows { get; set; } = [["ID", "Предприятие"]];

        public Task<IReadOnlyList<IReadOnlyList<string?>>> ReadAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Rows);
    }

    private sealed class Staff : ITaskStaffReader
    {
        private static readonly TaskStaffMember[] People =
            [new(1, "Директор", null), new(17, "Анастасія", null), new(18, "Вадим", null)];

        public Task<IReadOnlyList<TaskStaffMember>> ListAssigneesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TaskStaffMember>>(People[1..]);

        public Task<TaskStaffMember?> FindAssigneeAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(People[1..].FirstOrDefault(x => x.UserId == userId));

        public Task<TaskStaffMember?> FindAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(People.FirstOrDefault(x => x.UserId == userId));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
