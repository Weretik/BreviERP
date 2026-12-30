using Deals.Application.Abstractions.Identity;
using Deals.Application.Features.Sales.Queries.GetMonthDeals;
using Deals.Application.Features.Sales.Queries.GetMonthSales;
using Deals.Contracts.Sales;
using static UnitTests.Deals.Application.Editing.DealInputs;

namespace UnitTests.Deals.Application.Sales;

/// <summary>«Продажі за місяць» and the deals of a month for the salary (DEAL-004 R-03–R-07).</summary>
public sealed class MonthSalesTests
{
    private static readonly Guid Client = Guid.Parse("0193a1b2-0000-7000-8000-000000000001");
    private static readonly DateOnly Prepaid = new(2026, 12, 3);

    private DealsTestHarness _deals = null!;

    [SetUp]
    public void SetUp()
    {
        _deals = new DealsTestHarness();
        _deals.ActiveCustomers.Active[Client] = "ТОВ Клієнт";
        _deals.Staff.Active.AddRange([
            new DealStaffMember(1, "Директор Тест"), new DealStaffMember(5, "Менеджер Перший", true),
            new DealStaffMember(6, "Менеджер Другий", true)
        ]);
    }

    [TearDown]
    public void TearDown() => _deals.Dispose();

    private async Task<Guid> SaleAsync(decimal total, int? userId = 5, decimal retro = 0m, DateOnly? prepaidOn = null,
        DateTimeOffset? openedAt = null, string? result = null, string currency = "UAH", bool prepaid = true) =>
        (await _deals.CreateAsync(Input(Client, total: total) with
        {
            ResponsibleUserId = userId, RetroBonus = retro, PrepaidOn = prepaid ? prepaidOn ?? Prepaid : null,
            OpenedAt = openedAt, Result = result, Currency = currency
        })).Value.Id;

    private async Task<MonthSalesDto> SalesAsync(string month = "2026-12")
    {
        await using var db = _deals.NewContext();
        return (await new GetMonthSalesHandler(db, _deals.Staff).Handle(new GetMonthSalesQuery(month), default)).Value;
    }

    private async Task<IReadOnlyList<MonthDeal>> DealsAsync(int year = 2026, int month = 12)
    {
        await using var db = _deals.NewContext();
        return (await new GetMonthDealsHandler(db, _deals.Staff).Handle(new GetMonthDealsQuery(year, month), default)).Value;
    }

    [Test]
    public async Task The_month_counts_prepaid_deals_by_the_net_sum()
    {
        var id = await SaleAsync(100_000m, retro: 10_000m);
        await SaleAsync(20_000m, userId: 6);
        await SaleAsync(7_000m, prepaid: false, openedAt: DealsTestHarness.Now);
        await SaleAsync(8_000m, result: "failed");
        await SaleAsync(9_000m, currency: "USD");

        var sales = await SalesAsync();
        Assert.Multiple(() =>
        {
            Assert.That(sales.Total, Is.EqualTo(110_000m));
            Assert.That(sales.Count, Is.EqualTo(2));
            Assert.That(sales.WithoutPrepayment, Is.EqualTo(1));
            Assert.That(sales.Deals.Sum(x => x.Amount), Is.EqualTo(sales.Total));
            var first = sales.Deals.Single(x => x.Id == id);
            Assert.That((first.Amount, first.ResponsibleName, first.CustomerName, first.StageName, first.OpenedOn),
                Is.EqualTo((90_000m, "Менеджер Перший", "ТОВ Клієнт", "Нове", Prepaid)));
            Assert.That(sales.Managers.Select(x => (x.UserId, x.Total, x.Count)),
                Is.EqualTo(new (int?, decimal, int)[] { (6, 20_000m, 1), (5, 90_000m, 1) }));
        });
    }

    [Test]
    public async Task The_year_has_twelve_months_and_active_managers_show_without_sales()
    {
        await SaleAsync(1_000m, prepaidOn: new DateOnly(2026, 11, 10));
        var sales = await SalesAsync();
        Assert.Multiple(() =>
        {
            Assert.That(sales.Months.Select(x => x.Month).First(), Is.EqualTo("2026-01"));
            Assert.That(sales.Months, Has.Count.EqualTo(12));
            Assert.That(sales.Months[10].Total, Is.EqualTo(1_000m));
            Assert.That(sales.Months[10].Parts.Single(), Is.EqualTo(new SalesPartDto(5, 1_000m, 1)));
            Assert.That(sales.Months[11].Count, Is.Zero);
            Assert.That(sales.Managers.Select(x => (x.UserId, x.Count)), Is.EqualTo(new (int?, int)[] { (6, 0), (5, 0) }));
        });
    }

    [Test]
    public async Task Moving_the_opening_date_moves_the_deal_without_a_copy()
    {
        var id = await SaleAsync(5_000m);
        await _deals.EditAsync(id, 1, Input(Client, total: 5_000m) with
        {
            ResponsibleUserId = 5, PrepaidOn = Prepaid, OpenedAt = new DateTimeOffset(2026, 11, 28, 9, 0, 0, TimeSpan.Zero)
        });
        Assert.Multiple(async () =>
        {
            Assert.That((await SalesAsync()).Count, Is.Zero);
            Assert.That((await SalesAsync("2026-11")).Count, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task The_month_follows_the_Kyiv_calendar()
    {
        await SaleAsync(1m, openedAt: new DateTimeOffset(2026, 11, 30, 22, 30, 0, TimeSpan.Zero));
        await SaleAsync(2m, openedAt: new DateTimeOffset(2026, 11, 30, 21, 30, 0, TimeSpan.Zero));
        Assert.Multiple(async () =>
        {
            Assert.That((await SalesAsync()).Total, Is.EqualTo(1m));
            Assert.That((await SalesAsync("2026-11")).Total, Is.EqualTo(2m));
        });
    }

    [Test]
    public async Task A_deal_without_an_employee_is_listed_under_nobody()
    {
        await SaleAsync(3_000m, userId: null);
        var sales = await SalesAsync();
        Assert.Multiple(() =>
        {
            Assert.That(sales.Managers[^1], Is.EqualTo(new SalesManagerDto(null, "Без відповідального", 3_000m, 1)));
            Assert.That(sales.Managers.Sum(x => x.Total), Is.EqualTo(sales.Total));
        });
    }

    [Test]
    public async Task The_salary_reads_every_deal_of_the_month_with_the_reason()
    {
        await SaleAsync(100m, retro: 10m);
        await SaleAsync(200m, prepaid: false, openedAt: DealsTestHarness.Now);
        await SaleAsync(300m, result: "failed");
        await SaleAsync(400m, prepaidOn: new DateOnly(2026, 11, 2));

        var deals = await DealsAsync();
        Assert.Multiple(() =>
        {
            Assert.That(deals.OrderBy(x => x.Total).Select(x => x.Exclusion),
                Is.EqualTo(new MonthDealExclusion?[] { null, MonthDealExclusion.NoPrepayment, MonthDealExclusion.Failed }));
            Assert.That(deals.Single(x => x.Total == 100m),
                Has.Property(nameof(MonthDeal.RetroBonus)).EqualTo(10m).And.Property(nameof(MonthDeal.ResponsibleUserId)).EqualTo(5));
        });
    }

    [Test]
    public async Task A_KeepinCrm_name_stands_for_the_employee()
    {
        _deals.Staff.Active.Clear();
        _deals.KeepinCrmReturns(DealsTestHarness.Agreement(1));
        await _deals.ImportAsync();
        _deals.Staff.Active.Add(new DealStaffMember(9, "Олена", true));
        Assert.That((await DealsAsync()).Single().ResponsibleUserId, Is.EqualTo(9));
    }

    [TestCase("2026-13")]
    [TestCase("12.2026")]
    [TestCase("")]
    public void A_bad_month_is_refused(string month) =>
        Assert.That(new GetMonthSalesValidator().Validate(new GetMonthSalesQuery(month)).IsValid, Is.False);
}
