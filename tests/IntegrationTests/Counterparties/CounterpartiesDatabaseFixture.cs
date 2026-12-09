using Counterparties.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IntegrationTests.Counterparties;

/// <summary>
/// An isolated local database with the counterparties schema (CP-001). Uses BREVIERP_CRM_TEST_CONNECTION, the variable the
/// client tests used before the clients moved from Crm.
/// </summary>
public abstract class CounterpartiesDatabaseFixture
{
    private const string Prefix = "brevi_counterparties_test_";
    private string _database = null!;
    private string _adminConnection = null!;
    protected string Connection = null!;

    /// <summary>Whether the fixture migrates the counterparties schema itself; the data copy test migrates step by step.</summary>
    protected virtual bool MigrateOnSetUp => true;

    [OneTimeSetUp]
    public async Task CreateIsolatedDatabase()
    {
        var source = Environment.GetEnvironmentVariable("BREVIERP_CRM_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(source))
            Assert.Ignore("Set BREVIERP_CRM_TEST_CONNECTION to local PostgreSQL for isolated Counterparties tests.");
        var builder = new NpgsqlConnectionStringBuilder(source);
        if (builder.Host is not ("localhost" or "127.0.0.1" or "::1")) throw new InvalidOperationException("Only local PostgreSQL is allowed.");
        builder.Database = "postgres";
        _adminConnection = builder.ConnectionString;
        _database = Prefix + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(_adminConnection);
        await admin.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{_database}\"", admin);
        await create.ExecuteNonQueryAsync();
        builder.Database = _database;
        Connection = builder.ConnectionString;
        if (!MigrateOnSetUp) return;
        await using var db = Context();
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
    }

    [SetUp]
    public async Task ResetOwnDatabase()
    {
        if (!_database.StartsWith(Prefix, StringComparison.Ordinal)) throw new InvalidOperationException();
        if (!MigrateOnSetUp) return;
        await using var db = Context();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE counterparties.\"Customers\", counterparties.\"MutationRequests\", counterparties.\"Suppliers\" RESTART IDENTITY CASCADE");
    }

    [OneTimeTearDown]
    public async Task DropOwnDatabase()
    {
        if (string.IsNullOrWhiteSpace(_adminConnection) || string.IsNullOrWhiteSpace(_database)) return;
        if (!_database.StartsWith(Prefix, StringComparison.Ordinal)) throw new InvalidOperationException();
        NpgsqlConnection.ClearAllPools();
        await using var admin = new NpgsqlConnection(_adminConnection);
        await admin.OpenAsync();
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_database}\"", admin);
                await drop.ExecuteNonQueryAsync();
                break;
            }
            catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.ObjectInUse && attempt < 20)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500));
            }
        }
    }

    protected CounterpartiesDbContext Context() => new(new DbContextOptionsBuilder<CounterpartiesDbContext>()
        .UseNpgsql(Connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", CounterpartiesDbContext.Schema)).Options);
}
