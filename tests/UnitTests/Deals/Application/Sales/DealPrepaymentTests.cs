using Ardalis.Result;
using static UnitTests.Deals.Application.Editing.DealInputs;

namespace UnitTests.Deals.Application.Sales;

/// <summary>«Дата передоплати» in the deal form and the opening date it gives (DEAL-004 R-01, R-02, SC-03, SC-06).</summary>
public sealed class DealPrepaymentTests
{
    private static readonly Guid Client = Guid.Parse("0193a1b2-0000-7000-8000-000000000001");
    private static readonly DateOnly Prepaid = new(2026, 12, 3);
    private static readonly DateTimeOffset PrepaidStart = new(2026, 12, 2, 22, 0, 0, TimeSpan.Zero);

    private DealsTestHarness _deals = null!;

    [SetUp]
    public void SetUp()
    {
        _deals = new DealsTestHarness();
        _deals.ActiveCustomers.Active[Client] = "Клієнт";
    }

    [TearDown]
    public void TearDown() => _deals.Dispose();

    [Test]
    public async Task A_new_deal_opens_on_its_prepayment_day_unless_a_date_is_typed()
    {
        var byDefault = (await _deals.CreateAsync(Input(Client) with { PrepaidOn = Prepaid })).Value;
        var typed = new DateTimeOffset(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);
        var byHand = (await _deals.CreateAsync(Input(Client) with { PrepaidOn = Prepaid, OpenedAt = typed })).Value;
        Assert.Multiple(() =>
        {
            Assert.That(byDefault.PrepaidOn, Is.EqualTo(Prepaid));
            Assert.That(byDefault.OpenedAt, Is.EqualTo(PrepaidStart));
            Assert.That(byHand.OpenedAt, Is.EqualTo(typed));
        });
    }

    [Test]
    public async Task The_first_mark_moves_the_opening_date_and_later_changes_do_not()
    {
        var opened = new DateTimeOffset(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);
        var deal = (await _deals.CreateAsync(Input(Client) with { OpenedAt = opened })).Value;

        var marked = (await _deals.EditAsync(deal.Id, deal.Version, Input(Client) with { PrepaidOn = Prepaid })).Value;
        Assert.That(marked.OpenedAt, Is.EqualTo(PrepaidStart));

        var back = (await _deals.EditAsync(deal.Id, marked.Version,
            Input(Client) with { PrepaidOn = Prepaid, OpenedAt = opened })).Value;
        var moved = (await _deals.EditAsync(deal.Id, back.Version,
            Input(Client) with { PrepaidOn = Prepaid.AddDays(1) })).Value;
        Assert.Multiple(() =>
        {
            Assert.That(back.OpenedAt, Is.EqualTo(opened));
            Assert.That(moved.OpenedAt, Is.EqualTo(opened));
            Assert.That(moved.PrepaidOn, Is.EqualTo(Prepaid.AddDays(1)));
        });
    }

    [Test]
    public async Task A_future_prepayment_is_refused()
    {
        var result = await _deals.CreateAsync(Input(Client) with { PrepaidOn = new DateOnly(2026, 12, 10) });
        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(result.ValidationErrors.Single().ErrorMessage,
                Is.EqualTo("Дата передоплати не може бути в майбутньому."));
        });
    }

    [Test]
    public async Task KeepinCrm_never_clears_the_prepayment()
    {
        _deals.KeepinCrmReturns(DealsTestHarness.Agreement(1));
        await _deals.ImportAsync();
        Guid id;
        await using (var db = _deals.NewContext()) id = db.Deals.Single().Id.Value;
        await _deals.EditAsync(id, 0, Input(null, "Угода", "В роботі", 500m) with { PrepaidOn = Prepaid });

        _deals.KeepinCrmReturns(DealsTestHarness.Agreement(1, title: "Нова назва"));
        await _deals.ImportAsync();

        await using var after = _deals.NewContext();
        Assert.That(after.Deals.Single().PrepaidOn, Is.EqualTo(Prepaid));
    }
}
