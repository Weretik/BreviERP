using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months;
using ManagerPayroll.Domain.Months.Events;
using ManagerPayroll.Domain.Months.Payouts;
using static UnitTests.ManagerPayroll.Domain.SalaryDeals;

namespace UnitTests.ManagerPayroll.Domain;

/// <summary>The rules the root keeps: one payout per manager, a frozen month, days within the month (MPAY-001 R-03, R-06, R-07).</summary>
public sealed class PayrollMonthTests
{
    [Test]
    public void SC04_a_payout_keeps_a_copy_of_what_it_was_counted_from()
    {
        var month = Month(20);
        var payout = month.Pay(Order(5_600m, Deal(100_000m, 10_000m)), Now).Value;

        Assert.Multiple(() =>
        {
            Assert.That(payout.Amount, Is.EqualTo(5_600m));
            Assert.That((payout.WorkDays, payout.WorkedDays, payout.CommissionPercent), Is.EqualTo((20, 20, 4m)));
            Assert.That(payout.Deals.Single().Accrual, Is.EqualTo(3_600m));
            Assert.That(((IHasDomainEvents)month).DomainEvents.OfType<SalaryPayoutRecorded>().Single().Cancelled, Is.False);
        });
    }

    [Test]
    public void A_manager_is_paid_once()
    {
        var month = Month(20);
        month.Pay(Order(2_000m), Now);
        Assert.That(month.Pay(Order(2_000m), Now).Error, Is.EqualTo(PayrollMonthErrors.AlreadyPaid));
    }

    [Test]
    public void SC07_a_sum_other_than_the_shown_one_is_not_paid()
    {
        var month = Month(20);
        Assert.Multiple(() =>
        {
            Assert.That(month.Pay(Order(5_600m, Deal(90_000m, 10_000m)), Now).Error, Is.EqualTo(PayrollMonthErrors.Changed));
            Assert.That(month.Salaries, Is.Empty);
        });
    }

    [Test]
    public void Nothing_and_the_future_are_not_paid()
    {
        var month = Month(20);
        month.SetDays(20, new Dictionary<UserId, int?> { [Nastia] = 0 }, Now);
        var next = PayrollMonth.Create(Period("2027-01"), Now);
        Assert.Multiple(() =>
        {
            Assert.That(month.Pay(Order(0m), Now).Error, Is.EqualTo(PayrollMonthErrors.NothingToPay));
            Assert.That(month.Pay(Order(2_000m) with { PaidOn = Today.AddDays(1) }, Now).Error,
                Is.EqualTo(PayrollMonthErrors.PaidInFuture));
            Assert.That(next.Pay(Order(2_000m), Now).Error, Is.EqualTo(PayrollMonthErrors.NotStarted));
        });
    }

    [Test]
    public void SC09_a_cancelled_payout_frees_the_month()
    {
        var month = Month(20);
        var payout = month.Pay(Order(2_000m), Now).Value;
        var frozen = month.SetDays(20, new Dictionary<UserId, int?> { [Nastia] = 10 }, Now);
        var cancelled = month.CancelPayout(payout.Id, Now);
        var days = month.SetDays(20, new Dictionary<UserId, int?> { [Nastia] = 10 }, Now);

        Assert.Multiple(() =>
        {
            Assert.That(frozen.Error, Is.EqualTo(PayrollMonthErrors.DaysFrozen));
            Assert.That(cancelled.IsSuccess, Is.True);
            Assert.That(days.Value, Is.True);
            Assert.That(month.Pay(Order(1_000m), Now).IsSuccess, Is.True);
            Assert.That(month.CancelPayout(SalaryPayoutId.New(Now), Now).Error, Is.EqualTo(PayrollMonthErrors.PayoutNotFound));
        });
    }

    [TestCase(0, null)]
    [TestCase(31, null)]
    [TestCase(20, 21)]
    [TestCase(20, -1)]
    public void Days_stay_within_the_month(int workDays, int? worked) =>
        Assert.That(Month(20).SetDays(workDays, new Dictionary<UserId, int?> { [Nastia] = worked }, Now).IsFailure, Is.True);

    [Test]
    public void Fewer_working_days_than_someone_worked_are_refused_and_the_same_days_change_nothing()
    {
        var month = Month(20);
        month.SetDays(20, new Dictionary<UserId, int?> { [Nastia] = 18 }, Now);
        var version = month.Version;
        Assert.Multiple(() =>
        {
            Assert.That(month.SetDays(15, new Dictionary<UserId, int?>(), Now).Error, Is.EqualTo(SalaryErrors.WorkedDays));
            Assert.That(month.SetDays(20, new Dictionary<UserId, int?> { [Nastia] = 18 }, Now).Value, Is.False);
            Assert.That(month.Version, Is.EqualTo(version));
        });
    }

    private static PayrollMonth Month(int workDays)
    {
        var month = PayrollMonth.Create(Period(), Now);
        month.SetDays(workDays, new Dictionary<UserId, int?>(), Now);
        ((IHasDomainEvents)month).ClearDomainEvents();
        return month;
    }
}
