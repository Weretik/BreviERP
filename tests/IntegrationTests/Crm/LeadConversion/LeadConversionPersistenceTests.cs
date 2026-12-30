using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Customers.Leads;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Features.Leads.Commands.ConvertLead;
using Crm.Application.Features.Leads.Commands.CreateLead;
using Crm.Application.Features.Leads.Commands.RecordLeadCall;
using Crm.Application.Features.Leads.Commands.ReleaseLead;
using Crm.Application.Features.Leads.Queries.GetCustomerLeads;
using Crm.Application.Features.Leads.Queries.GetLead;
using Crm.Application.Features.Leads.Queries.GetLeadClientMatches;
using Crm.Application.Features.Leads.Queries.GetLeads;
using Crm.Application.Features.Leads.Queries.GetLeadStats;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;
using Crm.Application.Features.Leads.Shared.Converting;
using Crm.Application.Features.Tasks.Queries.GetTasks;
using Crm.Application.Features.Tasks.Shared.Access;
using Crm.Domain.Leads.Conversion;
using Crm.Domain.Leads.Enums;
using IntegrationTests.Crm.Support;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Crm.LeadConversion;

/// <summary>A lead becomes a client over the real crm schema (LEAD-003 SC-01…SC-10); the cards are in memory.</summary>
[NonParallelizable]
public sealed class LeadConversionPersistenceTests : CrmDatabaseFixture
{
    private static readonly LeadActor Anastasia = new(17, false);
    private static readonly LeadActor Vadym = new(18, false);

    private readonly Staff _staff = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 12, 30, 8, 0, 0, TimeSpan.Zero));
    private FakeLeadClients _clients = null!;
    private FakeCrmCustomers _customers = null!;

    [SetUp]
    public void NewCards()
    {
        _clients = new FakeLeadClients();
        _customers = new FakeCrmCustomers();
        _staff.Blocked.Clear();
    }

    private async Task<LeadDetailResponse> NewLead(string company = "Ромашка", LeadActor? owner = null)
    {
        await using var db = Context();
        return (await new CreateLeadHandler(db, _staff, _clock).Handle(new CreateLeadCommand(owner ?? Vadym,
            new CreateLeadInput(Guid.NewGuid(), company, "050 111 22 33", "info@site.ua", null, null, "Олена", "Нотатка", owner is not null)),
            default)).Value;
    }

    /// <summary>Records a call of the owner; with a next contact it makes the open «Подзвонити» task.</summary>
    private async Task<LeadDetailResponse> Call(LeadDetailResponse lead, LeadOutcome outcome, DateTimeOffset? next)
    {
        await using var db = Context();
        var result = await db.LeadCallResults.Where(x => x.Outcome == outcome).OrderBy(x => x.Id).FirstAsync();
        return (await new RecordLeadCallHandler(db, _staff, _customers, _clock).Handle(new RecordLeadCallCommand(
            new LeadActor(lead.Owner!.UserId, false), lead.Id,
            new RecordLeadCallInput(result.Id.Value, "Говорили", next, lead.Version, Guid.NewGuid())), default)).Value;
    }

    private async Task<Result<LeadDetailResponse>> Convert(LeadActor actor, LeadDetailResponse lead, Guid? requestId = null,
        Guid? customer = null, int? responsible = null, bool confirmNew = false)
    {
        await using var db = Context();
        return await new ConvertLeadHandler(db, _clients, new LeadResponsible(_staff), _clock).Handle(new ConvertLeadCommand(actor,
            lead.Id, new ConvertLeadInput(requestId ?? Guid.NewGuid(), lead.Version, customer, null, responsible, confirmNew)), default);
    }

    private async Task<IReadOnlyList<long>> CustomerTasks(Guid customer)
    {
        await using var db = Context();
        return (await new GetTasksHandler(db, _customers, _clock).Handle(
            new GetTasksQuery(new TaskActor(1, true), null, "All", null, CustomerPublicId: customer), default)).Value.Items
            .Select(x => x.Id).ToArray();
    }

    private static LeadClientMatch Match(params LeadClientReason[] reasons) =>
        new(Guid.NewGuid(), "ТОВ Ромашка", "12345678", "Настя", true, reasons);

    [Test]
    public async Task The_client_shows_the_lead_its_call_and_open_task_and_a_repeat_changes_nothing()
    {
        // SC-01, SC-04, SC-09: a manager converts a lead of another one.
        var lead = await Call(await NewLead(owner: Vadym), LeadOutcome.Callback, _clock.GetUtcNow().AddDays(1));
        var request = Guid.NewGuid();

        var converted = await Convert(Anastasia, lead, request);
        var repeat = await Convert(Anastasia, lead, request);
        var changed = await Convert(Anastasia, lead, request, confirmNew: true);
        var second = await Convert(Vadym, lead);

        Assert.That(converted.IsSuccess, Is.True, string.Join(",", converted.Errors));
        var client = converted.Value.Client!;
        var tasks = await CustomerTasks(client.CustomerPublicId);
        await using var db = Context();
        var leads = (await new GetCustomerLeadsHandler(db, _customers).Handle(new GetCustomerLeadsQuery(client.CustomerPublicId), default)).Value;
        var mine = (await new GetLeadsHandler(db, _clock).Handle(new GetLeadsQuery(Vadym, null, "Mine", null, null, 1, 20), default)).Value;
        var released = await new ReleaseLeadHandler(db, _clock).Handle(new ReleaseLeadCommand(Vadym, lead.Id, converted.Value.Version), default);
        Assert.Multiple(() =>
        {
            Assert.That(repeat.Value.Client, Is.EqualTo(client));
            Assert.That(changed.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(second.Errors.Single(), Is.EqualTo("Цей лід уже став клієнтом «Ромашка»."));
            Assert.That(_clients.Created, Is.EqualTo(1));
            Assert.That(_clients.Accepted.Single(), Has.Property(nameof(LeadClientCard.ResponsibleUserId)).EqualTo(18)
                .And.Property(nameof(LeadClientCard.ActorUserId)).EqualTo(17).And.Property(nameof(LeadClientCard.ContactName)).EqualTo("Олена"));
            Assert.That(tasks, Is.EqualTo(new[] { lead.OpenTaskId!.Value }), "the same open task, not a copy");
            Assert.That(leads.Single().Calls.Single().Comment, Is.EqualTo("Говорили"));
            Assert.That((leads.Single().Owner!.Name, leads.Single().ConvertedBy.Name, leads.Single().Note),
                Is.EqualTo(("Вадим", "Анастасія", "Нотатка")));
            Assert.That((mine.Total, mine.Mine, mine.All), Is.EqualTo((0, 0, 1)));
            Assert.That(released.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(converted.Value.NextContactAt, Is.Null);
        });
    }

    [Test]
    public async Task Two_people_at_once_make_one_client()
    {
        var lead = await NewLead(owner: Vadym);

        var results = await Task.WhenAll(Convert(Vadym, lead), Convert(Anastasia, lead));

        Assert.That(results.Select(x => x.Status), Is.EquivalentTo(new[] { ResultStatus.Ok, ResultStatus.Conflict }));
        Assert.That(_clients.Created, Is.EqualTo(1));
    }

    [Test]
    public async Task A_similar_card_needs_a_choice_and_a_sure_one_forbids_a_new_card()
    {
        // SC-02, SC-03
        var lead = await NewLead(owner: Vadym);
        _clients.Matches.Add(Match(LeadClientReason.Phone));
        var asked = await Convert(Vadym, lead);

        _clients.Matches.Insert(0, Match(LeadClientReason.TaxCode));
        var refused = await Convert(Vadym, lead, confirmNew: true);
        Assert.That(_clients.Accepted, Is.Empty);

        var chosen = await Convert(Vadym, lead, customer: _clients.Matches[0].PublicId);
        Assert.Multiple(() =>
        {
            Assert.That(asked.Errors.Single(), Does.StartWith("Знайдено схожого клієнта «ТОВ Ромашка»."));
            Assert.That(refused.Errors.Single(), Is.EqualTo("Клієнт «ТОВ Ромашка» уже є. Виберіть його картку."));
            Assert.That(chosen.Value.Client!.CustomerPublicId, Is.EqualTo(_clients.Matches[0].PublicId));
            Assert.That(_clients.Created, Is.Zero);
        });
    }

    [Test]
    public async Task Another_company_is_confirmed_and_an_unfinished_attempt_goes_on_with_its_card()
    {
        // SC-02, SC-07
        var other = await NewLead(owner: Vadym);
        _clients.Matches.Add(Match(LeadClientReason.Phone));
        Assert.That((await Convert(Vadym, other, confirmNew: true)).IsSuccess, Is.True);

        var unfinished = await NewLead("Сокіл", Vadym);
        _clients.Matches.Clear();
        _clients.Matches.Add(Match(LeadClientReason.Lead, LeadClientReason.TaxCode));
        Assert.That((await Convert(Vadym, unfinished)).IsSuccess, Is.True);
    }

    [Test]
    public async Task A_manager_is_chosen_for_a_free_lead_and_for_one_whose_manager_left()
    {
        // SC-05
        var free = await NewLead();
        var left = await NewLead("Сокіл", Anastasia);
        _staff.Blocked.Add(17);

        var without = await Convert(Vadym, free);
        var chosen = await Convert(Vadym, free, responsible: 18);
        var blocked = await Convert(Vadym, left);
        await using var db = Context();
        var matches = await new GetLeadClientMatchesHandler(db, _clients, new LeadResponsible(_staff))
            .Handle(new GetLeadClientMatchesQuery(left.Id, null), default);
        Assert.Multiple(() =>
        {
            Assert.That(without.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(chosen.Value.Owner!.Name, Is.EqualTo("Вадим"));
            Assert.That(blocked.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(matches.Value.NeedsResponsible, Is.True);
            Assert.That(matches.Value.Phones, Is.EqualTo(new[] { "+380501112233" }));
            Assert.That(matches.Value.Emails, Is.EqualTo(new[] { "info@site.ua" }));
        });
        Assert.That((await Convert(Vadym, left, responsible: 18)).Value.Owner!.Name, Is.EqualTo("Вадим"));
    }

    [Test]
    public async Task A_merged_card_keeps_the_lead_and_its_tasks()
    {
        // SC-10
        var lead = await Call(await NewLead(owner: Vadym), LeadOutcome.Callback, _clock.GetUtcNow().AddDays(1));
        var client = (await Convert(Vadym, lead)).Value.Client!;
        var survivor = _customers.Add("Головна");
        _customers.Merged[survivor] = [client.CustomerPublicId];
        _clients.Merge(lead.Id, new LeadCustomer(new CustomerId(1), survivor, "Головна"));

        await using var db = Context();
        var leads = (await new GetCustomerLeadsHandler(db, _customers).Handle(new GetCustomerLeadsQuery(survivor), default)).Value;
        var card = (await new GetLeadHandler(db, _clients, _clock).Handle(new GetLeadQuery(Vadym, lead.Id), default)).Value;
        var tasks = await CustomerTasks(survivor);
        Assert.Multiple(() =>
        {
            Assert.That(leads.Single().Id, Is.EqualTo(lead.Id));
            Assert.That((card.Client!.CustomerPublicId, card.Client.Name), Is.EqualTo((survivor, "Головна")));
            Assert.That(tasks, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task Statistics_count_a_lead_once()
    {
        // R-10: a call result «client» and the conversion are one client; a conversion alone counts too.
        var both = await Call(await NewLead(owner: Vadym), LeadOutcome.Client, null);
        await Convert(Vadym, both);
        await Convert(Anastasia, await NewLead("Сокіл", Vadym));

        await using var db = Context();
        var stats = (await new GetLeadStatsHandler(db, _clock).Handle(new GetLeadStatsQuery(null, null), default)).Value;
        Assert.That(stats.Managers.ToDictionary(x => x.Manager.Name, x => x.Clients),
            Is.EquivalentTo(new Dictionary<string, int> { ["Вадим"] = 1, ["Анастасія"] = 1 }));
    }

    private sealed class Staff : ITaskStaffReader
    {
        private static readonly TaskStaffMember[] People =
            [new(1, "Директор", null), new(17, "Анастасія", null), new(18, "Вадим", null)];

        public HashSet<int> Blocked { get; } = [];

        private IEnumerable<TaskStaffMember> Active => People.Where(x => !Blocked.Contains(x.UserId));

        public Task<IReadOnlyList<TaskStaffMember>> ListAssigneesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TaskStaffMember>>(Active.Where(x => x.UserId != 1).ToArray());

        public Task<TaskStaffMember?> FindAssigneeAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(Active.FirstOrDefault(x => x.UserId == userId && x.UserId != 1));

        public Task<TaskStaffMember?> FindAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(Active.FirstOrDefault(x => x.UserId == userId));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
