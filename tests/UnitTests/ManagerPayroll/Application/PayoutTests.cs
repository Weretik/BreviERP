using Ardalis.Result;
using ManagerPayroll.Application.Abstractions.Sources;
using ManagerPayroll.Application.Features.Months.Commands.SetPayrollDays;
using ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;
using static UnitTests.ManagerPayroll.Application.PayrollTestHarness;

namespace UnitTests.ManagerPayroll.Application;

/// <summary>«Виплатити» and «Скасувати виплату» with the expense in «Бухгалтерія» (MPAY-001 R-06–R-10).</summary>
public sealed class PayoutTests
{
    [Test]
    public async Task SC04_a_paid_month_stays_when_its_deals_rates_and_sales_change()
    {
        using var payroll = new PayrollTestHarness();
        var deal = payroll.Add(Nastia, 100_000m, 10_000m);
        Assert.That((await payroll.PayAsync(payroll.Payout(Nastia, 5_600m))).IsSuccess, Is.True);

        payroll.Replace(deal, deal with { Total = 500_000m });
        payroll.Add(Nastia, 30_000m);
        await payroll.SetRatesAsync(November, 10m, 9_000m);
        var days = await payroll.SetDaysAsync(20, new ManagerDaysInput(3, 1));
        var month = await payroll.ReadAsync();
        var nastia = month.Managers.Single(x => x.UserId == 3);

        Assert.Multiple(() =>
        {
            Assert.That(days.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That((nastia.Accrued, nastia.CommissionPercent, nastia.Deals.Single().Total), Is.EqualTo((5_600m, 4m, 100_000m)));
            Assert.That(nastia.Payout!.Expense, Is.EqualTo(PayoutExpenseState.Recorded));
            Assert.That(month.LeftOut.Single().Reason, Is.EqualTo(LeftOutReason.AfterPayout));
            Assert.That((month.Paid, month.ToPay), Is.EqualTo((5_600m, 9_000m)), "Вадим is still counted by the new rates");
            Assert.That(payroll.Expenses.Written.Single(), Has.Property("Amount").EqualTo(5_600m)
                .And.Property("ManagerName").EqualTo("Настя").And.Property("Description").EqualTo("Зарплата менеджера за 11.2026"));
        });
    }

    [Test]
    public async Task SC05_a_paid_deal_moved_to_another_month_or_manager_is_not_paid_again()
    {
        using var payroll = new PayrollTestHarness();
        var deal = payroll.Add(Nastia, 100_000m);
        await payroll.PayAsync(payroll.Payout(Nastia, 6_000m));
        payroll.Replace(deal, deal with { OpenedOn = new DateOnly(2026, 12, 1), ResponsibleUserId = Vadym.Id });

        var december = await payroll.ReadAsync("2026-12");

        Assert.Multiple(() =>
        {
            Assert.That(december.Managers.Select(x => x.Commission), Is.All.EqualTo(0m));
            Assert.That(december.LeftOut.Single().Reason, Is.EqualTo(LeftOutReason.AlreadyPaid));
        });
    }

    [Test]
    public async Task SC06_a_repeat_makes_one_payout_and_one_expense()
    {
        using var payroll = new PayrollTestHarness();
        var command = payroll.Payout(Nastia, 2_000m);

        var first = await payroll.PayAsync(command);
        var repeat = await payroll.PayAsync(command);
        var other = await payroll.PayAsync(command with { ExpectedAmount = 3_000m });
        var second = await payroll.PayAsync(command with { RequestId = Guid.NewGuid() });

        Assert.Multiple(() =>
        {
            Assert.That(first.IsSuccess && repeat.IsSuccess, Is.True);
            Assert.That(other.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(second.Status, Is.EqualTo(ResultStatus.Conflict), "the manager is paid already");
            Assert.That(payroll.Expenses.Written, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task SC07_a_changed_salary_and_what_accounting_refuses_save_nothing()
    {
        using var payroll = new PayrollTestHarness();
        var changed = await payroll.PayAsync(payroll.Payout(Nastia, 2_001m));
        var account = await payroll.PayAsync(payroll.Payout(Nastia, 2_000m) with { AccountId = Guid.NewGuid() });
        var category = await payroll.PayAsync(payroll.Payout(Nastia, 2_000m) with { CategoryId = Guid.NewGuid() });
        var early = await payroll.PayAsync(payroll.Payout(Nastia, 2_000m) with { PaidOn = new DateOnly(2026, 10, 31) });

        await using var db = payroll.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That(changed.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(account.ValidationErrors.Single().Identifier, Is.EqualTo("accountId"));
            Assert.That(category.ValidationErrors.Single().Identifier, Is.EqualTo("categoryId"));
            Assert.That(early.ValidationErrors.Single().Identifier, Is.EqualTo("paidOn"));
            Assert.That(db.Months.Any(), Is.False);
            Assert.That(db.OutboxMessages.Any(), Is.False);
        });
    }

    [Test]
    public async Task SC08_a_failed_expense_waits_and_is_written_by_the_next_dispatch()
    {
        using var payroll = new PayrollTestHarness();
        payroll.Expenses.Failure = "Рахунок в архіві.";
        await payroll.PayAsync(payroll.Payout(Nastia, 2_000m));
        var waiting = await payroll.ReadAsync();
        payroll.Expenses.Failure = null;
        await payroll.RetryOutboxAsync();
        var written = await payroll.ReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(StateOf(waiting), Is.EqualTo(PayoutExpenseState.Pending));
            Assert.That(StateOf(written), Is.EqualTo(PayoutExpenseState.Recorded));
        });
    }

    [Test]
    public async Task SC09_cancelling_voids_the_expense_and_the_month_is_paid_anew()
    {
        using var payroll = new PayrollTestHarness();
        var deal = payroll.Add(Nastia, 100_000m);
        await payroll.PayAsync(payroll.Payout(Nastia, 6_000m));
        var payout = (await payroll.ReadAsync()).Managers.Single(x => x.UserId == 3).Payout!;

        var cancelled = await payroll.CancelAsync(payout.Id);
        var repeat = await payroll.CancelAsync(payout.Id);
        payroll.Replace(deal, deal with { Total = 200_000m });
        var again = await payroll.PayAsync(payroll.Payout(Nastia, 10_000m));

        Assert.Multiple(() =>
        {
            Assert.That(cancelled.IsSuccess && repeat.IsSuccess && again.IsSuccess, Is.True);
            Assert.That(payroll.Expenses.Voided.Select(x => x.Value), Is.EqualTo(new[] { payout.Id }));
            Assert.That(payroll.Expenses.Written, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public async Task A_payout_cancelled_while_its_expense_is_written_leaves_no_active_expense()
    {
        using var payroll = new PayrollTestHarness();
        payroll.Expenses.AfterRecord = async () =>
        {
            payroll.Expenses.AfterRecord = null;
            await using var db = payroll.NewContext();
            db.Months.RemoveRange(db.Months);
            await db.SaveChangesAsync();
        };
        await payroll.PayAsync(payroll.Payout(Nastia, 2_000m));

        Assert.That(payroll.Expenses.Voided, Has.Count.EqualTo(1));
    }

    private static PayoutExpenseState StateOf(ManagerPayrollMonthDto month) =>
        month.Managers.Single(x => x.UserId == 3).Payout!.Expense;
}
