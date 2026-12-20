using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Queries.GetCustomerDealTotals;
using static UnitTests.Deals.Application.DealsTestHarness;

namespace UnitTests.Deals.Application;

/// <summary>Deal sums of a client for «Взаєморозрахунки» (REC-001 R-02, R-03, R-07).</summary>
public sealed class CustomerDealTotalsTests
{
    private static readonly Guid Client = Guid.NewGuid();
    private DealsTestHarness _harness = null!;

    [SetUp]
    public async Task SetUp()
    {
        _harness = new DealsTestHarness();
        _harness.Customers.Customers["7"] = new KeepinCrmCustomerMatch(Client, "ТОВ «Брев»");
        // Opened 8, 7, 6 and 5 December 2026 at 08:00 UTC (10:00 Kyiv).
        _harness.KeepinCrmReturns(
            Agreement(1, total: 1_000m),
            Agreement(2, total: 200.50m),
            Agreement(3, total: 300m) with { Result = "failed" },
            Agreement(4, total: 12_628.50m),
            Agreement(5, total: 999m, clientId: "8", clientName: "Інший клієнт"));
        Assert.That((await _harness.ImportAsync()).IsSuccess, Is.True);
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    private async Task<CustomerDealTotalsDto> TotalsAsync(DateOnly? from)
    {
        await using var db = _harness.NewContext();
        var result = await new GetCustomerDealTotalsHandler(db, new FakeDealCustomerLookup())
            .Handle(new GetCustomerDealTotalsQuery(Client, from), CancellationToken.None);
        Assert.That(result.IsSuccess, Is.True);
        return result.Value;
    }

    [Test]
    public async Task Deals_before_the_start_date_are_left_out_and_counted_apart()
    {
        var totals = await TotalsAsync(new DateOnly(2026, 12, 7));

        Assert.Multiple(() =>
        {
            Assert.That(totals.Count, Is.EqualTo(2), "8 and 7 December; the start day itself counts");
            Assert.That(totals.Amount, Is.EqualTo(1_200.50m));
            Assert.That(totals.LeftOutCount, Is.EqualTo(1), "5 December; the failed deal of 6 December is not a debt");
            Assert.That(totals.LeftOutAmount, Is.EqualTo(12_628.50m));
        });
    }

    [Test]
    public async Task Without_a_start_date_every_deal_but_failed_counts()
    {
        var totals = await TotalsAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(totals.Count, Is.EqualTo(3));
            Assert.That(totals.Amount, Is.EqualTo(13_829m));
            Assert.That(totals.LeftOutCount, Is.Zero);
            Assert.That(totals.LeftOutAmount, Is.Zero);
        });
    }
}
