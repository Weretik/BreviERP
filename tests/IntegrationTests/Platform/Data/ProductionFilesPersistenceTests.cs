using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Production.Application.Features.Files.Queries.GetProductionFiles;
using Production.Infrastructure.Persistence;

namespace IntegrationTests.Platform.Data;

/// <summary>
/// «Медіатека» on PostgreSQL (CAT-020, 2026-12-09): the task file list runs in SQL over the trigram search column, and
/// the data migration gives saved roles the new pages.
/// </summary>
[NonParallelizable]
public sealed class ProductionFilesPersistenceTests
{
    private const string IdentityBefore = "20261112210000_ExpandAccessActions";
    private string _database = null!;
    private string _connection = null!;
    private string _maintenance = null!;

    [SetUp]
    public async Task CreateDatabase()
    {
        var baseConnection = Environment.GetEnvironmentVariable("BREVIERP_CATALOG_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(baseConnection))
            Assert.Ignore("Set BREVIERP_CATALOG_TEST_CONNECTION to a PostgreSQL connection string.");
        _database = $"brevierp_files_{Guid.NewGuid():N}";
        var builder = new NpgsqlConnectionStringBuilder(baseConnection);
        _maintenance = new NpgsqlConnectionStringBuilder(builder.ConnectionString) { Database = "postgres" }.ConnectionString;
        builder.Database = _database;
        _connection = builder.ConnectionString;
        await MaintenanceAsync($"CREATE DATABASE \"{_database}\"");
    }

    [TearDown]
    public async Task DropDatabase()
    {
        NpgsqlConnection.ClearAllPools();
        await MaintenanceAsync($"DROP DATABASE IF EXISTS \"{_database}\" WITH (FORCE)");
    }

    [Test]
    public async Task Task_files_are_found_by_name_words_or_task_number_with_their_item()
    {
        await using var db = new ProductionDbContext(new DbContextOptionsBuilder<ProductionDbContext>()
            .UseNpgsql(_connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", ProductionDbContext.Schema)).Options);
        await db.Database.MigrateAsync();
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO production."Orders" ("Id", "Number", "ClientName", "ManagerName", "Status", "OrderDate", "CreatedAt", "CreatedByName", "UpdatedAt", "Version")
            VALUES (1, 12, 'Геофізика', 'Олена', 'New', '2026-12-01', now(), 'Олена', now(), 1),
                   (2, 13, 'Нафтогаз', 'Олена', 'New', '2026-12-01', now(), 'Олена', now(), 1);
            INSERT INTO production."Items" ("Id", "OrderId", "Position", "ModelName", "Quantity", "DueDate", "MainColor", "AdditionalColors", "Applications")
            VALUES (5, 1, 1, 'Куртка утеплена', 10, '2026-12-20', 'Синій', '[]', '[]');
            INSERT INTO production."OrderFiles" ("OrderId", "ItemId", "Kind", "Name", "ContentType", "Bytes", "Url", "StorageKey", "CreatedByName", "CreatedAt", "DeletedAt")
            VALUES (1, 5, 'Sizes', 'Розміри куртки.pdf', 'application/pdf', 1000, 'https://cdn.test/a.pdf', '/production/orders/12/a.pdf', 'Олена', now(), NULL),
                   (2, NULL, 'Photo', 'Макет.png', 'image/png', 500, 'https://cdn.test/b.png', '/production/orders/13/b.png', 'Олена', now(), NULL),
                   (2, NULL, 'Extra', 'Видалений.pdf', 'application/pdf', 10, 'https://cdn.test/c.pdf', '/production/orders/13/c.pdf', 'Олена', now(), now());
            """);
        var handler = new GetProductionFilesHandler(db);

        var byName = (await handler.Handle(new("КУРТКИ розміри", null, 1, 50), CancellationToken.None)).Value;
        var byNumber = (await handler.Handle(new("ц-00013", null, 1, 50), CancellationToken.None)).Value;
        var documents = (await handler.Handle(new(null, "document", 1, 50), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(byName.Items.Single().ItemName, Is.EqualTo("Куртка утеплена"));
            Assert.That(byName.Items.Single().ItemPosition, Is.EqualTo(1));
            Assert.That(byName.Items.Single().OrderNumber, Is.EqualTo(12));
            Assert.That(byNumber.Items.Select(x => x.Name), Is.EqualTo(new[] { "Макет.png" }));
            Assert.That(documents.Total, Is.EqualTo(1), "the deleted PDF is left out");
        });
    }

    [Test]
    public async Task Saved_roles_that_saw_photos_or_tasks_keep_seeing_passports_and_task_files()
    {
        await using var identity = new AppIdentityDbContext(new DbContextOptionsBuilder<AppIdentityDbContext>()
            .UseNpgsql(_connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", AppIdentityDbContext.Schema)).Options);
        await identity.Database.GetService<IMigrator>().MigrateAsync(IdentityBefore);
        await identity.Database.ExecuteSqlRawAsync("""
            INSERT INTO identity."AspNetRoles" ("Id", "Name", "NormalizedName", "Description", "Scope") VALUES
                (1, 'custom-a', 'CUSTOM-A', 'A', 'Admin'), (2, 'custom-b', 'CUSTOM-B', 'B', 'Admin'), (3, 'custom-c', 'CUSTOM-C', 'C', 'Admin');
            -- Braces are doubled: ExecuteSqlRaw reads the text as a format string.
            INSERT INTO identity.role_access (role_id, grants, version, updated_at) VALUES
                (1, '{{"media": 3, "production-orders": 1}}', 1, now()),
                (2, '{{"quotes": 7}}', 1, now()),
                (3, '{{"media": 1, "model-passports": 0}}', 1, now());
            """);

        await identity.Database.MigrateAsync();
        var grants = await identity.Database
            .SqlQueryRaw<string>("SELECT grants::text AS \"Value\" FROM identity.role_access ORDER BY role_id").ToListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(grants[0], Does.Contain("\"model-passports\": 1").And.Contain("\"production-files\": 1"));
            Assert.That(grants[1], Does.Not.Contain("model-passports").And.Not.Contain("production-files"));
            Assert.That(grants[2], Does.Contain("\"model-passports\": 0"), "the director's untick stays");
        });
    }

    private async Task MaintenanceAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_maintenance);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
