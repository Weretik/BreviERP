using BuildingBlocks.Domain.Identifiers.People;
using ManagerPayroll.Application.Features.Activity.EventHandlers;
using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months.Events;
using ManagerPayroll.Domain.Months.Payouts;
using ManagerPayroll.Domain.Rates;

namespace UnitTests.ManagerPayroll.Application;

/// <summary>What «Журнал дій» says about the managers' salary (MPAY-001 R-12).</summary>
public sealed class PayrollActivityTests
{
    private static readonly PayrollPeriod November = PayrollPeriod.Create("2026-11").Value;

    [TestCase(false, "Виплачено")]
    [TestCase(true, "Виплату скасовано")]
    public void A_payout_names_the_manager_the_month_and_the_sum(bool cancelled, string expected)
    {
        var entry = new SalaryPayoutActivity().Describe(new SalaryPayoutRecorded(November, new SalaryPayoutId(Guid.NewGuid()),
            "Настя", 5_600m, new DateOnly(2026, 12, 5), cancelled))!;
        Assert.Multiple(() =>
        {
            Assert.That(entry.SubjectTitle, Is.EqualTo("Настя, 11.2026"));
            Assert.That(entry.Summary, Does.StartWith(expected).And.Contains("05.12.2026"));
        });
    }

    [Test]
    public void Days_and_rates_list_only_what_changed()
    {
        var settings = new PayrollSettingsActivity();
        var days = settings.Describe(new SalaryDaysChanged(November, 21, 20, [new WorkedDaysChange(new UserId(3), null, 10)]))!;
        var rates = settings.Describe(new PayrollRatesChanged(new PayrollRateId(Guid.NewGuid()), November, SalaryRates.Default,
            SalaryRates.Create(5m, 2_000m).Value))!;
        Assert.Multiple(() =>
        {
            Assert.That(days.Changes, Has.Count.EqualTo(2));
            Assert.That(rates.Changes, Has.Count.EqualTo(1));
            Assert.That(settings.Describe(new object()), Is.Null);
        });
    }
}
