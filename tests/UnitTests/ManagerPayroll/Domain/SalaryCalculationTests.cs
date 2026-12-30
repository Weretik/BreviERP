using ManagerPayroll.Domain.Calculation;
using static UnitTests.ManagerPayroll.Domain.SalaryDeals;

namespace UnitTests.ManagerPayroll.Domain;

/// <summary>The salary formula of MPAY-001 R-02, R-03 with the client's own examples.</summary>
public sealed class SalaryCalculationTests
{
    [Test]
    public void SC01_full_month_is_four_percent_without_the_retro_bonus_and_the_fixed_part()
    {
        var salary = Count(20, 20, Deal(100_000m, 10_000m));

        Assert.Multiple(() =>
        {
            Assert.That(salary.SalesTotal, Is.EqualTo(100_000m));
            Assert.That(salary.RetroBonusTotal, Is.EqualTo(10_000m));
            Assert.That(salary.Base, Is.EqualTo(90_000m));
            Assert.That(salary.Commission, Is.EqualTo(3_600m));
            Assert.That(salary.FixedPart, Is.EqualTo(2_000m));
            Assert.That(salary.Amount, Is.EqualTo(5_600m));
        });
    }

    [TestCase(20, 10, 1000)]
    [TestCase(20, 0, 0)]
    [TestCase(21, 7, 666.67)]
    public void SC03_the_fixed_part_follows_the_days_worked(int workDays, int worked, decimal expected) =>
        Assert.That(Count(workDays, worked).FixedPart, Is.EqualTo(expected));

    [Test]
    public void The_commission_is_the_sum_of_the_rounded_lines()
    {
        var salary = Count(20, 20, Deal(100.13m), Deal(100.13m), Deal(100.13m));

        Assert.Multiple(() =>
        {
            Assert.That(salary.Lines.Select(x => x.Accrual), Is.All.EqualTo(4.01m));
            Assert.That(salary.Commission, Is.EqualTo(12.03m));
        });
    }

    [TestCase("2026-11", 21)]
    [TestCase("2026-12", 23)]
    [TestCase("2027-02", 20)]
    public void Working_days_are_monday_to_friday(string month, int expected) =>
        Assert.That(Period(month).DefaultWorkDays, Is.EqualTo(expected));

    [TestCase("2026-13")]
    [TestCase("11.2026")]
    [TestCase("1999-01")]
    [TestCase("")]
    [TestCase(null)]
    public void A_month_is_written_yyyy_mm(string? value) => Assert.That(PayrollPeriod.Create(value).IsFailure, Is.True);

    [TestCase(-0.01, 2000)]
    [TestCase(100.01, 2000)]
    [TestCase(4, -1)]
    [TestCase(4, 1_000_001)]
    public void Rates_have_limits(decimal percent, decimal fixedAmount) =>
        Assert.That(SalaryRates.Create(percent, fixedAmount).IsFailure, Is.True);

    private static SalaryCalculation Count(int workDays, int worked, params SalaryDeal[] deals) =>
        SalaryCalculation.Of(SalaryRates.Default, SalaryDays.Create(workDays, worked).Value, deals);
}
