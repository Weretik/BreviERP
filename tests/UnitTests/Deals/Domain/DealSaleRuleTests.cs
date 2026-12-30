using Deals.Domain.Deals;
using Deals.Domain.Sales;
using static UnitTests.Deals.Domain.DealTests;

namespace UnitTests.Deals.Domain;

/// <summary>«Дата передоплати» and which deals are sales (DEAL-004 R-01, R-03).</summary>
public sealed class DealSaleRuleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 30);

    private static Deal Saved() => Deal.Create(Details(customerId: Guid.NewGuid()), [], null, Now).Value;

    [TestCase(null, null, "UAH", DealSaleExclusion.NoPrepayment)]
    [TestCase("2026-12-03", "failed", "UAH", DealSaleExclusion.Failed)]
    [TestCase(null, "failed", "UAH", DealSaleExclusion.Failed)]
    [TestCase("2026-12-03", null, "USD", DealSaleExclusion.Currency)]
    [TestCase("2026-12-03", null, "UAH", null)]
    [TestCase("2026-12-03", "successful", "UAH", null)]
    [TestCase("2026-12-03", "archived", "UAH", null)]
    public void A_sale_is_prepaid_not_failed_and_in_hryvnia(string? prepaidOn, string? result, string currency,
        DealSaleExclusion? expected) =>
        Assert.That(DealSaleRule.Exclusion(prepaidOn is null ? null : DateOnly.Parse(prepaidOn), result, currency),
            Is.EqualTo(expected));

    [Test]
    public void The_prepayment_is_marked_moved_and_cleared()
    {
        var deal = Saved();
        Assert.Multiple(() =>
        {
            Assert.That(deal.PrepaidOn, Is.Null);
            Assert.That(deal.MarkPrepaid(Today, Today, Now).Value, Is.True);
            Assert.That(deal.PrepaidOn, Is.EqualTo(Today));
            Assert.That(deal.Version, Is.EqualTo(1));
            Assert.That(deal.MarkPrepaid(Today, Today, Now).Value, Is.False, "the same day changes nothing");
            Assert.That(deal.MarkPrepaid(null, Today, Now).Value, Is.True);
            Assert.That(deal.PrepaidOn, Is.Null);
        });
    }

    [Test]
    public void A_prepayment_cannot_be_in_the_future()
    {
        var deal = Saved();
        Assert.Multiple(() =>
        {
            Assert.That(deal.MarkPrepaid(Today.AddDays(1), Today, Now).Error, Is.EqualTo(DealErrors.PrepaidInFuture));
            Assert.That(deal.PrepaidOn, Is.Null);
        });
    }
}
