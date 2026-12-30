using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Application.Outbox;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.People;
using ManagerPayroll.Application.Abstractions.Sources;
using ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;
using ManagerPayroll.Application.Features.Payouts.Commands.CreatePayout;
using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months;
using ManagerPayroll.Domain.Months.Payouts;
using ManagerPayroll.Infrastructure.Persistence;
using ManagerPayroll.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Moq;
using Npgsql;

namespace IntegrationTests.ManagerPayroll;

/// <summary>
/// «Зарплата менеджерів» on PostgreSQL (MPAY-001): the migration on an empty database, a payout saved and read back,
/// two payouts at once and one deal in two payouts, which the unique indexes and the month's version refuse.
/// </summary>
[NonParallelizable]
public sealed class PayrollPersistenceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 8, 0, 0, TimeSpan.Zero);
    private static readonly PayrollManager Nastia = new(new UserId(3), "Настя");
    private static readonly PayrollPeriod November = PayrollPeriod.Create("2026-11").Value;
    private static readonly PayoutAccountDto Cash = new(Guid.NewGuid(), "Каса", new DateOnly(2026, 10, 1));
    private static readonly PayoutCategoryDto Salary = new(Guid.NewGuid(), "Зарплата", null);
    private readonly DealId _deal = new(Guid.CreateVersion7());
    private string _databaseName = null!;
    private string _connection = null!;
    private string _maintenance = null!;

    [SetUp]
    public async Task CreateDatabase()
    {
        var connection = Environment.GetEnvironmentVariable("BREVIERP_CATALOG_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
            Assert.Ignore("Set BREVIERP_CATALOG_TEST_CONNECTION to a PostgreSQL connection string with CREATE DATABASE permission.");
        _databaseName = $"brevierp_manager_payroll_{Guid.NewGuid():N}";
        var builder = new NpgsqlConnectionStringBuilder(connection);
        _maintenance = new NpgsqlConnectionStringBuilder(builder.ConnectionString) { Database = "postgres" }.ConnectionString;
        builder.Database = _databaseName;
        _connection = builder.ConnectionString;
        await ExecuteMaintenanceAsync($"CREATE DATABASE \"{_databaseName}\"");
        await using var db = Context();
        await db.Database.MigrateAsync();
    }

    [TearDown]
    public async Task DropDatabase()
    {
        if (_databaseName is null) return;
        NpgsqlConnection.ClearAllPools();
        await ExecuteMaintenanceAsync($"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)");
    }

    [Test]
    public async Task Two_payouts_at_once_leave_one_with_its_deals()
    {
        var results = await Task.WhenAll(PayAsync(), PayAsync());
        var month = await ReadAsync();
        var nastia = month.Managers.Single();

        await using var db = Context();
        Assert.Multiple(() =>
        {
            Assert.That(results.Count(x => x), Is.EqualTo(1));
            Assert.That((nastia.Accrued, nastia.Payout!.Expense), Is.EqualTo((5_600m, PayoutExpenseState.Pending)));
            Assert.That(nastia.Deals.Single(), Has.Property("Accrual").EqualTo(3_600m).And.Property("Base").EqualTo(90_000m));
            Assert.That(db.OutboxMessages.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task A_deal_is_in_one_payout_ever_and_free_again_after_a_cancel()
    {
        await SaveAsync(November, 3);
        var december = PayrollPeriod.Create("2026-12").Value;
        var twice = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(december, 4));
        Assert.That(twice!.IsRace(), Is.True);

        await using (var db = Context())
        {
            var month = await db.Months.Include(x => x.Salaries).ThenInclude(x => x.Payout!).ThenInclude(x => x.Deals).SingleAsync();
            month.CancelPayout(month.Salaries.Single().Payout!.Id, Now);
            await db.SaveChangesAsync();
        }

        await Assert.DoesNotThrowAsync(() => SaveAsync(december, 4));
    }

    private async Task<bool> PayAsync()
    {
        await using var db = Context();
        var result = await new CreatePayoutHandler(new PayrollMonthRepository(db), db, Deals(), Staff(), Expenses(),
            Mock.Of<IOutboxDispatcher>(), new FixedTime()).Handle(new CreatePayoutCommand(Guid.NewGuid(), November.ToString(),
            3, Cash.Id, Salary.Id, new DateOnly(2026, 12, 5), 5_600m, "director@example.com"), CancellationToken.None);
        return result.IsSuccess;
    }

    private async Task<ManagerPayrollMonthDto> ReadAsync()
    {
        await using var db = Context();
        return (await new GetPayrollMonthHandler(db, Deals(), Staff(), Expenses())
            .Handle(new GetPayrollMonthQuery(November.ToString()), CancellationToken.None)).Value;
    }

    private async Task SaveAsync(PayrollPeriod period, int userId)
    {
        await using var db = Context();
        var month = PayrollMonth.Create(period, Now);
        var day = new DateOnly(2026, 11, 3);
        var paid = month.Pay(new PayoutOrder(new UserId(userId), "Менеджер", SalaryRates.Default,
            [new SalaryDeal(_deal, "Кітелі", null, day, day, 100m, 0m)], 2_004m, new DateOnly(2026, 12, 5),
            new DateOnly(2026, 12, 5), "director@example.com", RequestKey.Create(Guid.NewGuid(), new string('a', 64))), Now);
        Assert.That(paid.IsSuccess, Is.True);
        db.Months.Add(month);
        await db.SaveChangesAsync();
    }

    private IPayrollDealReader Deals()
    {
        var day = new DateOnly(2026, 11, 3);
        var reader = new Mock<IPayrollDealReader>();
        reader.Setup(x => x.ReadAsync(November, It.IsAny<CancellationToken>())).ReturnsAsync(
            [new PayrollDeal(_deal, "Кітелі", "ТОВ Діксон", Nastia.Id, Nastia.Name, day, day, 100_000m, 10_000m, null)]);
        return reader.Object;
    }

    private static IPayrollStaffReader Staff()
    {
        var staff = new Mock<IPayrollStaffReader>();
        staff.Setup(x => x.ListAsync(It.IsAny<IReadOnlyCollection<UserId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Nastia]);
        return staff.Object;
    }

    private static IPayrollExpenseBook Expenses()
    {
        var book = new Mock<IPayrollExpenseBook>();
        book.Setup(x => x.GetChoicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PayoutChoices(new DateOnly(2026, 10, 1), [Cash], [Salary]));
        book.Setup(x => x.FindAsync(It.IsAny<IReadOnlyCollection<SalaryPayoutId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<SalaryPayoutId, bool>());
        return book.Object;
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private ManagerPayrollDbContext Context() => new(new DbContextOptionsBuilder<ManagerPayrollDbContext>()
        .UseNpgsql(_connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", ManagerPayrollDbContext.Schema)).Options);

    private async Task ExecuteMaintenanceAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_maintenance);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
