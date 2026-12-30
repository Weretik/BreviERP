using Deals.Application.Abstractions.Identity;
using Deals.Application.Features.Sales.Queries.GetMonthDeals;
using Deals.Application.Features.Sales.Queries.GetMonthSales;
using Deals.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;
using Npgsql;

namespace IntegrationTests.Deals;

/// <summary>«Продажі за місяць» on PostgreSQL (DEAL-004): Kyiv month borders and the net sums of prepaid deals.</summary>
[NonParallelizable]
public sealed class MonthSalesPersistenceTests
{
    private string _databaseName = null!;
    private string _connection = null!;
    private string _maintenance = null!;

    [SetUp]
    public async Task CreateDatabase()
    {
        var connection = Environment.GetEnvironmentVariable("BREVIERP_CATALOG_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
            Assert.Ignore("Set BREVIERP_CATALOG_TEST_CONNECTION to a PostgreSQL connection string with CREATE DATABASE permission.");
        _databaseName = $"brevierp_month_sales_{Guid.NewGuid():N}";
        _maintenance = new NpgsqlConnectionStringBuilder(connection) { Database = "postgres" }.ConnectionString;
        _connection = new NpgsqlConnectionStringBuilder(connection) { Database = _databaseName }.ConnectionString;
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
    public async Task A_month_starts_and_ends_at_midnight_in_kyiv()
    {
        await using var db = Context();
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO deals."Deals" ("Id", "Title", "Total", "RetroBonus", "Currency", "OpenedAt", "PrepaidOn",
                "ResponsibleUserId", "ResponsibleName", "CreatedAt", "UpdatedAt", "Version")
            VALUES (gen_random_uuid(), 'Перша', 100000, 10000, 'UAH', '2026-11-30T22:00:00Z', '2026-12-01', 5, 'Олена', now(), now(), 0),
                   (gen_random_uuid(), 'Листопад', 500, 0, 'UAH', '2026-11-30T21:59:00Z', '2026-11-30', 5, 'Олена', now(), now(), 0),
                   (gen_random_uuid(), 'Без передоплати', 700, 0, 'UAH', '2026-12-10T08:00:00Z', NULL, 5, 'Олена', now(), now(), 0);
            """);
        var staff = new Mock<IDealStaffLookup>();
        staff.Setup(x => x.ListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([new DealStaffMember(5, "Олена", true)]);

        var sales = (await new GetMonthSalesHandler(db, staff.Object)
            .Handle(new GetMonthSalesQuery("2026-12"), CancellationToken.None)).Value;
        var deals = (await new GetMonthDealsHandler(db, staff.Object)
            .Handle(new GetMonthDealsQuery(2026, 12), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That((sales.Total, sales.Count, sales.WithoutPrepayment), Is.EqualTo((90_000m, 1, 1)));
            Assert.That(sales.Months[10].Total, Is.EqualTo(500m));
            Assert.That(deals.Select(x => x.Title), Is.EqualTo(new[] { "Перша", "Без передоплати" }));
        });
    }

    private DealsDbContext Context() => new(new DbContextOptionsBuilder<DealsDbContext>()
        .UseNpgsql(_connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", DealsDbContext.Schema)).Options);

    private async Task ExecuteMaintenanceAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_maintenance);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
