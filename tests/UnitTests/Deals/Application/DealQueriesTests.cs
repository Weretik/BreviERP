using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using Deals.Application.Abstractions.Counterparties;
using Deals.Application.Abstractions.Identity;
using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Queries.GetDeal;
using Deals.Application.Features.Deals.Queries.GetDealOptions;
using Deals.Application.Features.Deals.Queries.GetDeals;
using static UnitTests.Deals.Application.DealsTestHarness;

namespace UnitTests.Deals.Application;

/// <summary>«Угоди» list, card and options (DEAL-001 R-07, R-08; DEAL-002 R-06, R-07).</summary>
public sealed class DealQueriesTests
{
    private static readonly Guid Client = Guid.NewGuid();
    private DealsTestHarness _harness = null!;

    [SetUp]
    public async Task SetUp()
    {
        _harness = new DealsTestHarness();
        _harness.Customers.Customers["7"] = new KeepinCrmCustomerMatch(Client, "ТОВ «Брев»");
        _harness.KeepinCrmReturns(
            Agreement(1, title: "#725 - Замовлення з сайту", stage: "В роботі", jobs: [Job("Книга"), Job("Ручка", 1m, 5m)]),
            Agreement(2, title: "Пошиття курток", stage: "Виконано", clientId: "8", clientName: "Марія Коваль"),
            Agreement(3, title: "Халати для кухні", stage: "В роботі", clientId: "9", clientName: "Олег’s кафе"));
        Assert.That((await _harness.ImportAsync()).IsSuccess, Is.True);
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    private async Task<DealsPageDto> ListAsync(GetDealsQuery query)
    {
        await using var db = _harness.NewContext();
        var result = await new GetDealsHandler(db, new FakeDealCustomerLookup(), _harness.Staff).Handle(query, CancellationToken.None);
        Assert.That(result.IsSuccess, Is.True);
        return result.Value;
    }

    [Test]
    public async Task A_client_card_lists_merged_and_unlinked_deals_by_name_with_totals()
    {
        var lookup = new FakeDealCustomerLookup();
        var card = Guid.NewGuid();
        lookup.Links[card] = new DealCustomerLink([card, Client], [" Марія Коваль".Trim()]);
        await using var db = _harness.NewContext();

        var page = (await new GetDealsHandler(db, lookup, _harness.Staff).Handle(new GetDealsQuery(CustomerId: card),
            CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(page.Items.Select(x => x.KeepinCrmAgreementId), Is.EquivalentTo(new long?[] { 1, 2 }),
                "the merged client's deal and the KeepinCRM deal with the card's name");
            Assert.That(page.Totals, Is.EqualTo(new[] { new DealCurrencyTotal("UAH", 2, 1000m) }));
        });
    }

    [Test]
    public async Task The_list_is_newest_opened_first_and_paged()
    {
        var first = await ListAsync(new GetDealsQuery(PageSize: 2));
        var second = await ListAsync(new GetDealsQuery(Page: 2, PageSize: 2));

        Assert.Multiple(() =>
        {
            Assert.That(first.Total, Is.EqualTo(3));
            Assert.That(first.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 1, 2 }));
            Assert.That(second.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 3 }));
            Assert.That(first.Items[0].CustomerId, Is.EqualTo(Client));
            Assert.That(first.Items[0].Total, Is.EqualTo(500m));
        });
    }

    [TestCase("замовлення сайту", 1L)]
    [TestCase("КОВАЛЬ", 2L)]
    [TestCase("олег's", 3L)]
    public async Task Search_finds_every_word_in_title_or_client(string search, long expected) =>
        Assert.That((await ListAsync(new GetDealsQuery(Search: search))).Items.Select(x => x.KeepinCrmAgreementId),
            Is.EqualTo(new long?[] { expected }));

    [Test]
    public async Task Search_treats_wildcards_as_text() =>
        Assert.That((await ListAsync(new GetDealsQuery(Search: "%"))).Total, Is.Zero);

    [Test]
    public async Task Stage_and_client_filters_combine()
    {
        var stage = await ListAsync(new GetDealsQuery(Stage: "В роботі"));
        var client = await ListAsync(new GetDealsQuery(CustomerId: Client));
        var both = await ListAsync(new GetDealsQuery(Stage: "Виконано", CustomerId: Client));

        Assert.Multiple(() =>
        {
            Assert.That(stage.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 1, 3 }));
            Assert.That(client.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 1 }));
            Assert.That(both.Total, Is.Zero);
        });
    }

    [Test]
    public async Task The_opened_period_includes_both_kyiv_days()
    {
        // The deals open on 8, 7 and 6 December 2026 at 08:00 UTC (10:00 Kyiv).
        static DateOnly Day(int d) => new(2026, 12, d);
        var middle = await ListAsync(new GetDealsQuery(OpenedFrom: Day(7), OpenedTo: Day(7)));
        var from = await ListAsync(new GetDealsQuery(OpenedFrom: Day(7)));
        var to = await ListAsync(new GetDealsQuery(OpenedTo: Day(7)));
        var none = await ListAsync(new GetDealsQuery(OpenedFrom: Day(9)));

        Assert.Multiple(() =>
        {
            Assert.That(middle.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 2 }));
            Assert.That(from.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 1, 2 }));
            Assert.That(to.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 2, 3 }));
            Assert.That(none.Total, Is.Zero);
        });
    }

    [Test]
    public async Task The_responsible_filter_keeps_that_employee_and_combines_with_the_period()
    {
        using var harness = new DealsTestHarness();
        harness.Staff.Active.Add(new DealStaffMember(5, "Олена"));
        harness.KeepinCrmReturns(Agreement(1), Agreement(2, total: 700m));
        Assert.That((await harness.ImportAsync()).IsSuccess, Is.True);
        await using var db = harness.NewContext();
        var handler = new GetDealsHandler(db, new FakeDealCustomerLookup(), harness.Staff);

        var mine = (await handler.Handle(new GetDealsQuery(ResponsibleUserId: 5), CancellationToken.None)).Value;
        var other = (await handler.Handle(new GetDealsQuery(ResponsibleUserId: 6), CancellationToken.None)).Value;
        var inDay = (await handler.Handle(new GetDealsQuery(ResponsibleUserId: 5, OpenedFrom: new DateOnly(2026, 12, 7),
            OpenedTo: new DateOnly(2026, 12, 7)), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(mine.Total, Is.EqualTo(2));
            Assert.That(other.Total, Is.Zero);
            Assert.That(inDay.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 2 }));
            Assert.That(inDay.Totals, Is.EqualTo(new[] { new DealCurrencyTotal("UAH", 1, 700m) }));
        });
    }

    [Test]
    public async Task The_responsible_filter_finds_imported_deals_that_carry_only_the_name()
    {
        using var harness = new DealsTestHarness();
        // Imported before the employee had an account, so no deal is linked: «Олена» is only a saved name.
        harness.KeepinCrmReturns(Agreement(1), Agreement(2, stage: "Нове"));
        Assert.That((await harness.ImportAsync()).IsSuccess, Is.True);
        harness.Staff.Active.Add(new DealStaffMember(5, "ОЛЕНА"));
        harness.Staff.Active.Add(new DealStaffMember(6, "Вадим"));
        await using var db = harness.NewContext();
        var handler = new GetDealsHandler(db, new FakeDealCustomerLookup(), harness.Staff);

        var hers = (await handler.Handle(new GetDealsQuery(ResponsibleUserId: 5), CancellationToken.None)).Value;
        var narrowed = (await handler.Handle(new GetDealsQuery(ResponsibleUserId: 5, Stage: "Нове",
            OpenedFrom: new DateOnly(2026, 12, 7), OpenedTo: new DateOnly(2026, 12, 7)), CancellationToken.None)).Value;
        var other = (await handler.Handle(new GetDealsQuery(ResponsibleUserId: 6), CancellationToken.None)).Value;
        harness.Staff.Active.Add(new DealStaffMember(7, "Олена"));
        var shared = (await handler.Handle(new GetDealsQuery(ResponsibleUserId: 5), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(hers.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 1, 2 }));
            Assert.That(hers.Totals, Is.EqualTo(new[] { new DealCurrencyTotal("UAH", 2, 1000m) }));
            Assert.That(narrowed.Items.Select(x => x.KeepinCrmAgreementId), Is.EqualTo(new long?[] { 2 }));
            Assert.That(other.Total, Is.Zero);
            Assert.That(shared.Total, Is.Zero, "a name two employees share is given to neither");
        });
    }

    [Test]
    public async Task The_card_has_every_field_and_the_lines_in_order()
    {
        var id = (await ListAsync(new GetDealsQuery(Search: "сайту"))).Items.Single().Id;
        await using var db = _harness.NewContext();

        var deal = (await new GetDealHandler(db).Handle(new GetDealQuery(id), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(deal.Title, Is.EqualTo("#725 - Замовлення з сайту"));
            Assert.That(deal.CustomerName, Is.EqualTo("ТОВ «Брев»"));
            Assert.That(deal.ResponsibleName, Is.EqualTo("Олена"));
            Assert.That(deal.FunnelName, Is.EqualTo("Продажі"));
            Assert.That(deal.KeepinCrmAgreementId, Is.EqualTo(1));
            Assert.That(deal.Lines.Select(x => (x.Position, x.Title, x.Total)),
                Is.EqualTo(new[] { (1, "Книга", 246.24m), (2, "Ручка", 5m) }));
        });
    }

    [Test]
    public async Task An_unknown_deal_is_not_found()
    {
        await using var db = _harness.NewContext();

        var result = await new GetDealHandler(db).Handle(new GetDealQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(result.Errors, Is.EqualTo(new[] { "Угоду не знайдено." }));
        });
    }

    [Test]
    public async Task Options_are_the_employees_the_funnels_in_use_and_the_stage_list_in_order()
    {
        _harness.Staff.Active.Add(new DealStaffMember(5, "Олена"));
        await using var db = _harness.NewContext();
        var result = await new GetDealOptionsHandler(db, _harness.Staff)
            .Handle(new GetDealOptionsQuery(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            // The import added «Виконано», which the list lacked, to its end (DEAL-003 D2).
            Assert.That(result.Value.StageNames, Is.EqualTo(Stages.Append("Виконано")));
            Assert.That(result.Value.FunnelNames, Is.EqualTo(new[] { "Продажі" }));
            Assert.That(result.Value.Responsibles, Is.EqualTo(new[] { new DealResponsibleOptionDto(5, "Олена") }));
        });
    }

    [Test]
    public async Task A_card_has_its_version_and_is_not_changed_in_Brevi_after_an_import()
    {
        await using var db = _harness.NewContext();
        var id = (await db.Deals.AsNoTracking().FirstAsync()).Id.Value;
        var card = await new GetDealHandler(db).Handle(new GetDealQuery(id), CancellationToken.None);

        Assert.That((card.Value.Version, card.Value.ChangedInBrevi), Is.EqualTo((0, false)));
    }
}
