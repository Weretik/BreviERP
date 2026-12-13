using Ardalis.Result;
using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;
using Deals.Domain.Deals.KeepinCrm;
using Microsoft.EntityFrameworkCore;
using UnitTests.Deals.Application.Editing;
using static UnitTests.Deals.Application.DealsTestHarness;

namespace UnitTests.Deals.Application.KeepinCrm;

/// <summary>«Оновити з KeepinCRM» on «Угоди» (DEAL-001 R-01–R-06).</summary>
public sealed class ImportDealsFromKeepinCrmHandlerTests
{
    private DealsTestHarness _harness = null!;

    [SetUp]
    public void SetUp() => _harness = new DealsTestHarness();

    [TearDown]
    public void TearDown() => _harness.Dispose();

    [Test]
    public async Task First_import_adds_every_deal_with_lines_and_links_known_clients()
    {
        var client = Guid.NewGuid();
        _harness.Customers.Customers["7"] = new KeepinCrmCustomerMatch(client, "Іван Петренко (Brevi)");
        _harness.KeepinCrmReturns(
            Agreement(1, jobs: [Job("Книга"), Job("Ручка", 3m, 10m)]),
            Agreement(2, clientId: "99", clientName: "Невідомий клієнт"),
            Agreement(3, clientId: null, clientName: null));

        var result = await _harness.ImportAsync();

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(new ImportDealsFromKeepinCrmResponse(3, 3, 0, 0, 1, 0, []))
            .Using<ImportDealsFromKeepinCrmResponse>(SameCounts));
        await using var db = _harness.NewContext();
        var deals = await db.Deals.Include(x => x.Lines).OrderBy(x => x.KeepinCrmAgreementId).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(deals.Select(x => x.KeepinCrmAgreementId!.Value.Value), Is.EqualTo(new[] { 1L, 2L, 3L }));
            Assert.That((deals[0].CustomerPublicId, deals[0].CustomerName), Is.EqualTo(((Guid?)client, "Іван Петренко (Brevi)")));
            Assert.That((deals[1].CustomerPublicId, deals[1].CustomerName), Is.EqualTo(((Guid?)null, "Невідомий клієнт")));
            Assert.That(deals[2].CustomerName, Is.Null);
            Assert.That(deals[0].Lines.OrderBy(x => x.Position).Select(x => x.Title), Is.EqualTo(new[] { "Книга", "Ручка" }));
            Assert.That(deals[1].Lines, Is.Empty);
            Assert.That(_harness.Customers.Calls, Has.Count.EqualTo(1), "one batched client lookup");
            Assert.That(_harness.Customers.Calls[0], Is.EquivalentTo(new[] { "7", "99" }));
            Assert.That(_harness.Lock.Released, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task A_repeat_adds_nothing_and_leaves_unchanged_deals_untouched()
    {
        _harness.KeepinCrmReturns(Agreement(1, jobs: [Job()]), Agreement(2));
        await _harness.ImportAsync();
        await using var before = _harness.NewContext();
        var stamps = await before.Deals.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.UpdatedAt, x.Version));
        _harness.Time.Advance(TimeSpan.FromHours(1));

        var result = await _harness.ImportAsync();

        await using var after = _harness.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That((result.Value.Added, result.Value.Updated, result.Value.Unchanged), Is.EqualTo((0, 0, 2)));
            Assert.That(after.Deals.Count(), Is.EqualTo(2));
            Assert.That(after.Deals.AsNoTracking().ToDictionary(x => x.Id, x => (x.UpdatedAt, x.Version)), Is.EqualTo(stamps));
        });
    }

    [Test]
    public async Task A_changed_agreement_updates_its_deal_and_replaces_its_lines()
    {
        _harness.KeepinCrmReturns(Agreement(1, jobs: [Job("Книга")]), Agreement(2));
        await _harness.ImportAsync();
        _harness.Time.Advance(TimeSpan.FromHours(1));
        _harness.KeepinCrmReturns(Agreement(1, stage: "Виконано", jobs: [Job("Зошит", 5m, 1m)]), Agreement(2),
            Agreement(3));

        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        var deal = await db.Deals.Include(x => x.Lines).SingleAsync(x => x.Title == "Угода" && x.StageName == "Виконано");
        Assert.Multiple(() =>
        {
            Assert.That((result.Value.Added, result.Value.Updated, result.Value.Unchanged), Is.EqualTo((1, 1, 1)));
            Assert.That(deal.Lines.Select(x => (x.Title, x.Quantity)), Is.EqualTo(new[] { ("Зошит", 5m) }));
            Assert.That(deal.UpdatedAt, Is.EqualTo(DealsTestHarness.Now.AddHours(1)));
            Assert.That(db.Set<global::Deals.Domain.Deals.DealLine>().Count(), Is.EqualTo(1), "old lines are deleted");
        });
    }

    [Test]
    public async Task Unavailable_KeepinCRM_changes_nothing()
    {
        _harness.KeepinCrmReturns(Agreement(1));
        await _harness.ImportAsync();
        _harness.Source.Answer = KeepinCrmAgreementsResult.Unavailable("KeepinCRM недоступний. Дані в Brevi не змінено.");

        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.Unavailable));
            Assert.That(result.Errors, Is.EqualTo(new[] { "KeepinCRM недоступний. Дані в Brevi не змінено." }));
            Assert.That(db.Deals.Count(), Is.EqualTo(1));
            Assert.That(_harness.Customers.Calls, Has.Count.EqualTo(1), "nothing more is read");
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
            Assert.That(_harness.Source.Calls, Is.Zero);
        });
    }

    [Test]
    public async Task An_impossible_agreement_is_skipped_with_its_reason_and_the_rest_is_saved()
    {
        _harness.KeepinCrmReturns(Agreement(1, jobs: [new KeepinCrmAgreementJob("Повернення", null, -1m, 10m, -10m)]),
            Agreement(2));

        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Added, Is.EqualTo(1));
            Assert.That(result.Value.Skipped, Is.EqualTo(new[] { "#1: Кількість у рядку угоди не може бути від'ємною." }));
            Assert.That(db.Deals.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task An_agreement_listed_twice_is_one_deal()
    {
        _harness.KeepinCrmReturns(Agreement(1, title: "Стара"), Agreement(1, title: "Нова"));

        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That((result.Value.Received, result.Value.Added), Is.EqualTo((1, 1)));
            Assert.That(db.Deals.Single().Title, Is.EqualTo("Нова"));
        });
    }

    [Test]
    public async Task Nothing_received_saves_nothing_and_calls_no_lookup()
    {
        var result = await _harness.ImportAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Received, Is.Zero);
            Assert.That(_harness.Customers.Calls, Is.Empty);
        });
    }

    [Test]
    public async Task A_deal_changed_in_Brevi_is_counted_and_kept_as_it_is()
    {
        var client = Guid.NewGuid();
        _harness.Customers.Customers["7"] = new KeepinCrmCustomerMatch(client, "Іван Петренко");
        _harness.KeepinCrmReturns(Agreement(1, stage: "Нове"), Agreement(2, stage: "Нове"));
        await _harness.ImportAsync();
        await using (var read = _harness.NewContext())
        {
            var first = await read.Deals.AsNoTracking().SingleAsync(x => x.KeepinCrmAgreementId == new KeepinCrmAgreementId(1));
            var edited = await _harness.EditAsync(first.Id.Value, first.Version,
                DealInputs.Input(customerId: client, stage: "Змінено в Brevi"));
            Assert.That(edited.IsSuccess, Is.True, string.Join(' ', edited.Errors));
        }

        _harness.KeepinCrmReturns(Agreement(1, stage: "Оплачено"), Agreement(2, stage: "Оплачено"));
        var result = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        var stages = await db.Deals.AsNoTracking().OrderBy(x => x.KeepinCrmAgreementId).Select(x => x.StageName).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That((result.Value.Updated, result.Value.ChangedInBrevi), Is.EqualTo((1, 1)));
            Assert.That(stages, Is.EqualTo(new[] { "Змінено в Brevi", "Оплачено" }));
        });
    }

    private static bool SameCounts(ImportDealsFromKeepinCrmResponse a, ImportDealsFromKeepinCrmResponse b) =>
        (a.Received, a.Added, a.Updated, a.Unchanged, a.CustomerNotFound, a.ChangedInBrevi, a.Skipped.Count)
        == (b.Received, b.Added, b.Updated, b.Unchanged, b.CustomerNotFound, b.ChangedInBrevi, b.Skipped.Count);
}
