using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using ManagerPayroll.Application.Abstractions.Sources;
using ManagerPayroll.Application.Features.Months.Commands.SetPayrollDays;
using ManagerPayroll.Application.Features.Rates.Queries.GetPayrollRates;
using static UnitTests.ManagerPayroll.Application.PayrollTestHarness;

namespace UnitTests.ManagerPayroll.Application;

/// <summary>The month as it is counted before anyone is paid, its days and rates (MPAY-001 R-01–R-05, R-08).</summary>
public sealed class PayrollMonthTests
{
    [Test]
    public async Task SC01_SC02_each_manager_gets_the_percent_of_their_sales_and_the_fixed_part()
    {
        using var payroll = new PayrollTestHarness();
        payroll.Add(Nastia, 100_000m, 10_000m);
        payroll.Add(Vadym, 50_000m);
        payroll.Add(Nastia, 70_000m, leftOut: LeftOutReason.NoPrepayment);
        payroll.Add(Nastia, 10_000m, openedOn: "2026-12-01");

        var month = await payroll.ReadAsync();
        var nastia = month.Managers.Single(x => x.UserId == 3);

        Assert.Multiple(() =>
        {
            Assert.That((nastia.SalesTotal, nastia.Base, nastia.Commission, nastia.FixedPart, nastia.Accrued),
                Is.EqualTo((100_000m, 90_000m, 3_600m, 2_000m, 5_600m)));
            Assert.That(nastia.Deals.Single().Accrual, Is.EqualTo(3_600m));
            Assert.That(month.Managers.Select(x => x.Name), Is.EqualTo(new[] { "Вадим", "Настя" }));
            Assert.That((month.Accrued, month.Paid, month.ToPay), Is.EqualTo((9_600m, 0m, 9_600m)));
            Assert.That(month.WorkDays, Is.EqualTo(21));
            Assert.That(month.LeftOut.Single().Reason, Is.EqualTo(LeftOutReason.NoPrepayment));
        });
    }

    [Test]
    public async Task Deals_without_a_manager_are_listed_and_a_blocked_manager_with_sales_stays()
    {
        using var payroll = new PayrollTestHarness();
        var blocked = new PayrollManager(new UserId(9), "Ірина");
        payroll.Staff.Blocked.Add(blocked);
        payroll.Add(null, 1_000m);
        payroll.Add(new PayrollManager(new UserId(1), "Адмін"), 2_000m);
        payroll.Add(blocked, 10_000m);

        var month = await payroll.ReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(month.LeftOut.Select(x => (x.ManagerName, x.Reason)), Is.EqualTo(new[]
                { ((string?)null, LeftOutReason.NoManager), ("Адмін", LeftOutReason.NoManager) }));
            Assert.That(month.Managers.Single(x => x.UserId == 9).Commission, Is.EqualTo(400m));
        });
    }

    [Test]
    public async Task SC03_days_change_the_fixed_part_and_an_unknown_manager_is_refused()
    {
        using var payroll = new PayrollTestHarness();
        var saved = await payroll.SetDaysAsync(20, new ManagerDaysInput(3, 10));
        var unknown = await payroll.SetDaysAsync(20, new ManagerDaysInput(77, 10));
        var tooMany = await payroll.SetDaysAsync(20, new ManagerDaysInput(3, 21));

        var month = await payroll.ReadAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved.IsSuccess, Is.True);
            Assert.That(unknown.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(tooMany.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(month.WorkDays, Is.EqualTo(20));
            Assert.That(month.Managers.Select(x => (x.UserId, x.WorkedDays, x.FixedPart)),
                Is.EquivalentTo(new[] { (3, 10, 1_000m), (4, 20, 2_000m) }));
        });
    }

    [Test]
    public async Task SC10_rates_apply_from_their_month_on()
    {
        using var payroll = new PayrollTestHarness();
        await payroll.SetRatesAsync("2026-12", 5m, 3_000m);
        await payroll.SetRatesAsync("2026-12", 6m, 3_000m);
        await payroll.SetRatesAsync("2027-02", 6m, 3_000m);

        var november = await payroll.ReadAsync();
        var january = await payroll.ReadAsync("2027-01");
        await using var db = payroll.NewContext();
        var rates = (await new GetPayrollRatesHandler(db).Handle(new GetPayrollRatesQuery(), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That((november.CommissionPercent, november.FixedAmount), Is.EqualTo((4m, 2_000m)));
            Assert.That((january.CommissionPercent, january.FixedAmount), Is.EqualTo((6m, 3_000m)));
            Assert.That(rates, Is.EqualTo(new[] { new ManagerPayrollRatesDto("2026-12", 6m, 3_000m) }),
                "the same rates again add no row");
        });
    }
}
