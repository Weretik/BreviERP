using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.People;
using ManagerPayroll.Application.Abstractions.Sources;
using ManagerPayroll.Application.Features.Months.Commands.SetPayrollDays;
using ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;
using ManagerPayroll.Application.Features.Payouts.Commands.CancelPayout;
using ManagerPayroll.Application.Features.Payouts.Commands.CreatePayout;
using ManagerPayroll.Application.Features.Rates.Commands.SetPayrollRates;
using ManagerPayroll.Infrastructure.Persistence;
using ManagerPayroll.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using UnitTests.TestSupport;

namespace UnitTests.ManagerPayroll.Application;

/// <summary>«Зарплата менеджерів» on SQLite in memory: Настя and Вадим, November 2026, fake deals and «Бухгалтерія».</summary>
internal sealed class PayrollTestHarness : IDisposable
{
    public const string November = "2026-11";
    public const string Director = "director@example.com";
    public static readonly DateTimeOffset Now = new(2026, 12, 5, 8, 0, 0, TimeSpan.Zero);
    public static readonly PayrollManager Nastia = new(new UserId(3), "Настя");
    public static readonly PayrollManager Vadym = new(new UserId(4), "Вадим");

    private readonly SqliteConnection _connection;

    public PayrollTestHarness()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
        Staff.Active.AddRange([Nastia, Vadym]);
    }

    public FakeTimeProvider Time { get; } = new(Now);
    public FakePayrollDeals Deals { get; } = new();
    public FakePayrollStaff Staff { get; } = new();
    public FakeExpenseBook Expenses { get; } = new();

    public ManagerPayrollDbContext NewContext() =>
        new(new DbContextOptionsBuilder<ManagerPayrollDbContext>().UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteInstantsCustomizer>().Options);

    /// <summary>A deal of the manager opened and prepaid on the day; <paramref name="leftOut"/> makes it not a sale.</summary>
    public PayrollDeal Add(PayrollManager? manager, decimal total, decimal retro = 0, string openedOn = "2026-11-03",
        LeftOutReason? leftOut = null)
    {
        var day = DateOnly.Parse(openedOn, System.Globalization.CultureInfo.InvariantCulture);
        var deal = new PayrollDeal(new DealId(Guid.CreateVersion7()), $"Угода {Deals.All.Count + 1}", "ТОВ Діксон", manager?.Id,
            manager?.Name, day, leftOut == LeftOutReason.NoPrepayment ? null : day, total, retro, leftOut);
        Deals.All.Add(deal);
        return deal;
    }

    public void Replace(PayrollDeal deal, PayrollDeal changed) => Deals.All[Deals.All.IndexOf(deal)] = changed;

    public async Task<ManagerPayrollMonthDto> ReadAsync(string month = November)
    {
        await using var db = NewContext();
        return (await new GetPayrollMonthHandler(db, Deals, Staff, Expenses)
            .Handle(new GetPayrollMonthQuery(month), CancellationToken.None)).Value;
    }

    public CreatePayoutCommand Payout(PayrollManager manager, decimal expected, string month = November) =>
        new(Guid.NewGuid(), month, manager.Id.Value, FakeExpenseBook.Cash.Id, FakeExpenseBook.Salary.Id,
            new DateOnly(2026, 12, 5), expected, Director);

    public async Task<Result> PayAsync(CreatePayoutCommand command)
    {
        await using var db = NewContext();
        return await new CreatePayoutHandler(new PayrollMonthRepository(db), db, Deals, Staff, Expenses,
            new InlinePayrollOutbox(this), Time).Handle(command, CancellationToken.None);
    }

    public async Task<Result> CancelAsync(Guid payoutId)
    {
        await using var db = NewContext();
        return await new CancelPayoutHandler(new PayrollMonthRepository(db), db, new InlinePayrollOutbox(this), Time)
            .Handle(new CancelPayoutCommand(payoutId, Director), CancellationToken.None);
    }

    public async Task<Result> SetDaysAsync(int workDays, params ManagerDaysInput[] managers)
    {
        await using var db = NewContext();
        return await new SetPayrollDaysHandler(new PayrollMonthRepository(db), Staff, db, Time)
            .Handle(new SetPayrollDaysCommand(November, workDays, managers), CancellationToken.None);
    }

    public async Task<Result> SetRatesAsync(string from, decimal percent, decimal fixedAmount)
    {
        await using var db = NewContext();
        return await new SetPayrollRatesHandler(db, Time)
            .Handle(new SetPayrollRatesCommand(from, percent, fixedAmount), CancellationToken.None);
    }

    public Task RetryOutboxAsync() => new InlinePayrollOutbox(this).DispatchDueAsync(CancellationToken.None);

    public void Dispose() => _connection.Dispose();
}
