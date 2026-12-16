using Counterparties.Domain.Customers;
using Counterparties.Infrastructure.Persistence.Migrations;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Reference.Infrastructure.Persistence;

namespace IntegrationTests.Counterparties;

/// <summary>
/// CP-001: in release 1 the first Counterparties migration copies clients (crm) and suppliers (reference) with the same
/// ids, the identities start past the old crm sequences with a gap, a second run changes nothing, the old tables stay for
/// a rollback, and the operator's catch-up script copies what the previous API wrote after the copy. Release 2 drops the
/// old tables, keeps the copy, and refuses to drop rows that release 1 never copied.
/// </summary>
[NonParallelizable]
public sealed class CounterpartiesDataCopyTests : CounterpartiesDatabaseFixture
{
    private const string CrmBeforeMove = "20261127124936_LinkQuotesToCustomerPublicId";
    private const string ReferenceBeforeMove = "20261115192314_IndexUnsentOutbox";
    private const string CrmRelease1 = "20261209140143_MoveCustomersToCounterparties";
    private const string ReferenceRelease1 = "20261209140241_MoveSuppliersToCounterparties";
    private static readonly Guid Agro = Guid.Parse("8d1f0f43-3d4c-4c7e-9a43-0b6b0b8c1a41");
    private static readonly Guid Merged = Guid.Parse("1c8f5a8e-55f0-4d0e-8a77-2f3e0c7d5b57");
    private static readonly DateTimeOffset Created = new(2026, 9, 1, 8, 30, 0, TimeSpan.Zero);

    protected override bool MigrateOnSetUp => false;

    /// <summary>Each test starts from the previous release: no schema of the three modules.</summary>
    [SetUp]
    public Task DropModuleSchemas() =>
        Execute("DROP SCHEMA IF EXISTS counterparties CASCADE; DROP SCHEMA IF EXISTS crm CASCADE; DROP SCHEMA IF EXISTS reference CASCADE;");

    [Test]
    public async Task Copies_with_the_same_ids_starts_past_the_old_sequences_and_a_second_run_is_a_no_op()
    {
        await MigrateToRelease1Async();

        await using (var db = Context())
        {
            var agro = await db.Customers.AsNoTracking().Include(x => x.Contacts).ThenInclude(x => x.Channels)
                .Include(x => x.ExternalIdentities).SingleAsync(x => x.PublicId == Agro);
            var merged = await db.Customers.AsNoTracking().SingleAsync(x => x.PublicId == Merged);
            Assert.Multiple(() =>
            {
                Assert.That(agro.Id, Is.EqualTo(new CustomerId(41)));
                Assert.That(agro.Revision, Is.EqualTo(3));
                Assert.That(agro.CreatedAt, Is.EqualTo(Created));
                Assert.That(agro.Contacts.Single().Channels.Single().NormalizedValue, Is.EqualTo("380501112233"));
                Assert.That(agro.ExternalIdentities.Single().ExternalId, Is.EqualTo("100"));
                Assert.That(merged.Id, Is.EqualTo(new CustomerId(57)));
                Assert.That(merged.MergedIntoId, Is.EqualTo(new CustomerId(41)));
            });
        }
        var counts = await Counts();
        Assert.That(counts, Is.EqualTo(new[] { 2L, 1, 1, 1, 1, 2 }));
        Assert.That(await Scalar<string>("SELECT \"KeepinCrmId\" FROM counterparties.\"Suppliers\" WHERE \"Id\" = 9"), Is.EqualTo("220810"));

        // The identity starts past the old sequence (60, ahead of the largest copied id 57) plus the gap, so an id the
        // previous API still hands out never meets an id of the new module; a table without a used sequence starts past
        // its largest copied id.
        Assert.That(await NewCustomerIdAsync(), Is.EqualTo(new CustomerId(OldCustomerSequence + InitialCounterparties.IdentityGap)));
        Assert.That(await Starts(), Is.EqualTo(new[] { 1060L, 1005, 1008, 1003, 1012 }));

        // A second run of the copy (the idempotent script applied twice) adds and changes nothing.
        await Execute(InitialCounterparties.CopySql);
        await using (var db = Context()) await db.Database.MigrateAsync();
        Assert.That(await Counts(), Is.EqualTo(new[] { 3L, 1, 1, 1, 1, 2 }));
        Assert.That(await Starts(), Is.EqualTo(new[] { 1060L, 1005, 1008, 1003, 1012 }));
        Assert.That(await NewCustomerIdAsync(), Is.EqualTo(new CustomerId(1061)));

        // Release 1 keeps the old tables for a rollback; only the fabric and accessory foreign keys to suppliers are gone.
        Assert.Multiple(async () =>
        {
            Assert.That(await Scalar<long>("SELECT count(*) FROM crm.\"Customers\""), Is.EqualTo(2));
            Assert.That(await Scalar<long>("SELECT count(*) FROM reference.\"Suppliers\""), Is.EqualTo(2));
            Assert.That(await Scalar<long>("SELECT count(*) FROM pg_constraint WHERE conname IN " +
                "('FK_FabricsReference_Suppliers_ProviderId', 'FK_GarmentAccessoriesReference_Suppliers_SupplierId')"), Is.Zero);
            Assert.That(await Scalar<long>("SELECT count(*) FROM pg_indexes WHERE indexname IN " +
                "('IX_FabricsReference_ProviderId', 'IX_GarmentAccessoriesReference_SupplierId')"), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task Catch_up_copies_late_rows_of_the_previous_api_under_the_right_parent_and_is_idempotent()
    {
        await MigrateToRelease1Async();
        var newCustomer = await NewCustomerIdAsync(); // the new API is live: it takes 1060

        // The previous API, still serving until traffic moves, writes after the copy through the old sequences.
        await Execute(LateRows);
        var catchUp = await File.ReadAllTextAsync(SpecFile("catch-up.sql"));
        await Execute(catchUp);
        await Execute(catchUp);

        Assert.Multiple(async () =>
        {
            Assert.That(newCustomer, Is.EqualTo(new CustomerId(1060)));
            Assert.That(await Scalar<string>("SELECT \"DisplayName\" FROM counterparties.\"Customers\" WHERE \"Id\" = 61"),
                Is.EqualTo("ТОВ «Пізній»"));
            Assert.That(await Scalar<long>("SELECT \"CustomerId\" FROM counterparties.\"CustomerContacts\" WHERE \"Id\" = 6"),
                Is.EqualTo(61));
            Assert.That(await Scalar<long>("SELECT \"CustomerId\" FROM counterparties.\"CustomerContacts\" WHERE \"Id\" = 7"),
                Is.EqualTo(41));
            Assert.That(await Scalar<long>("SELECT \"ContactId\" FROM counterparties.\"ContactChannels\" WHERE \"Id\" = 9"),
                Is.EqualTo(6));
            Assert.That(await Scalar<string>("SELECT \"Name\" FROM counterparties.\"Suppliers\" WHERE \"Id\" = 10"),
                Is.EqualTo("Пізній постачальник"));
            Assert.That(await Counts(), Is.EqualTo(new[] { 4L, 3, 2, 1, 1, 3 }));
        });

        // Nothing is left for the operator: the check lists no missing row, clash, used-up gap or late change.
        await Execute(await File.ReadAllTextAsync(SpecFile("row-count-check.sql")));
        Assert.That(await Scalar<long>("SELECT count(*) FROM crm.\"CustomerContacts\" o WHERE NOT EXISTS " +
            "(SELECT 1 FROM counterparties.\"CustomerContacts\" n WHERE n.\"Id\" = o.\"Id\")"), Is.Zero);
    }

    [Test]
    public async Task Release_2_drops_the_old_tables_and_keeps_the_copy()
    {
        await MigrateToRelease1Async();
        var before = await Counts();

        await using (var crm = Crm()) await crm.Database.MigrateAsync();
        await using (var reference = Reference()) await reference.Database.MigrateAsync();
        // The idempotent script applied twice: the drops run again on a database without the tables.
        await using (var crm = Crm()) await crm.Database.ExecuteSqlRawAsync(DropLegacyTables);

        Assert.Multiple(async () =>
        {
            Assert.That(await Scalar<long>("SELECT count(*) FROM pg_class WHERE relnamespace IN ('crm'::regnamespace, " +
                "'reference'::regnamespace) AND relname IN ('Customers', 'CustomerContacts', 'ContactChannels', " +
                "'CustomerExternalIdentities', 'MutationRequests', 'Suppliers', 'Customers_Id_seq', 'CustomerContacts_Id_seq', " +
                "'ContactChannels_Id_seq', 'CustomerExternalIdentities_Id_seq', 'MutationRequests_Id_seq')"), Is.Zero);
            Assert.That(await Counts(), Is.EqualTo(before));
            Assert.That(await Scalar<long>("SELECT count(*) FROM pg_indexes WHERE indexname IN " +
                "('IX_FabricsReference_ProviderId', 'IX_GarmentAccessoriesReference_SupplierId')"), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task Release_2_stops_when_release_1_never_copied_the_clients()
    {
        await using (var crm = Crm())
            await crm.GetService<IMigrator>().MigrateAsync(CrmBeforeMove);
        await using (var reference = Reference())
            await reference.GetService<IMigrator>().MigrateAsync(ReferenceBeforeMove);
        await Execute(OldRows);

        await using (var crm = Crm())
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => crm.Database.MigrateAsync());
            Assert.That(error!.MessageText, Does.Contain("deploy release 1 first"));
        }
        await using (var reference = Reference())
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => reference.Database.MigrateAsync());
            Assert.That(error!.MessageText, Does.Contain("deploy release 1 first"));
        }
        Assert.Multiple(async () =>
        {
            Assert.That(await Scalar<long>("SELECT count(*) FROM crm.\"Customers\""), Is.EqualTo(2));
            Assert.That(await Scalar<long>("SELECT count(*) FROM reference.\"Suppliers\""), Is.EqualTo(2));
        });
    }

    private const int OldCustomerSequence = 60;

    private const string DropLegacyTables = """
        DROP TABLE IF EXISTS crm."ContactChannels"; DROP TABLE IF EXISTS crm."CustomerExternalIdentities";
        DROP TABLE IF EXISTS crm."CustomerContacts"; DROP TABLE IF EXISTS crm."MutationRequests";
        DROP TABLE IF EXISTS crm."Customers"; DROP TABLE IF EXISTS reference."Suppliers";
        """;

    /// <summary>
    /// Crm and Reference at the release before CP-001 with its rows, then every migration of release 1 (the old tables
    /// still there) and the Counterparties ones.
    /// </summary>
    private async Task MigrateToRelease1Async()
    {
        await using (var crm = Crm())
            await crm.GetService<IMigrator>().MigrateAsync(CrmBeforeMove);
        await using (var reference = Reference())
            await reference.GetService<IMigrator>().MigrateAsync(ReferenceBeforeMove);
        await Execute(OldRows);
        // The previous API had already handed out client ids up to 60 (rows 58–60 were deleted or never saved).
        await Execute($"SELECT setval(pg_get_serial_sequence('crm.\"Customers\"', 'Id'), {OldCustomerSequence})");

        await using (var crm = Crm()) await crm.GetService<IMigrator>().MigrateAsync(CrmRelease1);
        await using (var reference = Reference()) await reference.GetService<IMigrator>().MigrateAsync(ReferenceRelease1);
        await using (var db = Context()) await db.Database.MigrateAsync();
    }

    private async Task<CustomerId> NewCustomerIdAsync()
    {
        await using var db = Context();
        var next = Customer.Create("organization", "ТОВ «Новий " + Guid.NewGuid().ToString("N")[..6] + "»", null, null,
            new UserId(1)).Value;
        db.Customers.Add(next);
        await db.SaveChangesAsync();
        return next.Id;
    }

    private async Task<long[]> Starts()
    {
        string[] tables = ["Customers", "CustomerContacts", "ContactChannels", "CustomerExternalIdentities", "MutationRequests"];
        var starts = new List<long>();
        foreach (var table in tables)
            starts.Add(await Scalar<long>("SELECT seqstart FROM pg_sequence WHERE seqrelid = " +
                $"pg_get_serial_sequence('counterparties.\"{table}\"', 'Id')::regclass"));
        return [.. starts];
    }

    private static string SpecFile(string name)
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "BreviERP.sln"))) root = root.Parent;
        Assert.That(root, Is.Not.Null);
        return Path.Combine(root!.FullName, "docs", "sdd", "specs", "counterparties", "001-counterparties-module", name);
    }

    /// <summary>
    /// What the previous API writes after the copy: a client and its contact and channel through the old sequences, a
    /// contact of a copied client, and a supplier with the next free id.
    /// </summary>
    private const string LateRows = """
        INSERT INTO crm."Customers" ("PublicId", "Kind", "DisplayName", "NormalizedName", "LegalName", "TaxIdentity", "OwnerId", "Active", "Revision", "CreatedAt", "UpdatedAt", "MergedIntoId", "KeepinSyncedAt")
        VALUES ('5b0d7a61-2c1e-4a8f-9a77-61e0c7d5b061', 'organization', 'ТОВ «Пізній»', 'тов пізній', null, null, 1, true, 1, now(), now(), null, null);
        SELECT setval(pg_get_serial_sequence('crm."CustomerContacts"', 'Id'), 5);
        INSERT INTO crm."CustomerContacts" ("PublicId", "CustomerId", "Name", "Position", "Active", "IsPrimary")
        VALUES ('5b0d7a61-2c1e-4a8f-9a77-61e0c7d5b006', 61, 'Ірина', null, true, true),
               ('5b0d7a61-2c1e-4a8f-9a77-61e0c7d5b007', 41, 'Петро', null, true, false);
        SELECT setval(pg_get_serial_sequence('crm."ContactChannels"', 'Id'), 8);
        INSERT INTO crm."ContactChannels" ("ContactId", "Kind", "Value", "NormalizedValue")
        VALUES (6, 'phone', '+380 67 000 00 09', '380670000009');
        INSERT INTO reference."Suppliers" ("Id", "Name", "IsActive", "KeepinCrmId") VALUES (10, 'Пізній постачальник', true, null);
        """;

    private const string OldRows = """
        INSERT INTO crm."Customers" ("Id", "PublicId", "Kind", "DisplayName", "NormalizedName", "LegalName", "TaxIdentity", "OwnerId", "Active", "Revision", "CreatedAt", "UpdatedAt", "MergedIntoId", "KeepinSyncedAt")
        VALUES (41, '8d1f0f43-3d4c-4c7e-9a43-0b6b0b8c1a41', 'organization', 'ТОВ «Агро»', 'тов агро', null, '12345678', 1, true, 3, '2026-09-01 08:30:00+00', '2026-10-01 08:30:00+00', null, null),
               (57, '1c8f5a8e-55f0-4d0e-8a77-2f3e0c7d5b57', 'organization', 'Агро дубль', 'агро дубль', null, null, 1, false, 2, '2026-09-02 08:30:00+00', '2026-10-02 08:30:00+00', 41, null);
        INSERT INTO crm."CustomerContacts" ("Id", "PublicId", "CustomerId", "Name", "Position", "Active", "IsPrimary")
        VALUES (5, 'f3b0e3a4-0f7c-4d3e-b3c2-5c1e2a9d0a05', 41, 'Олена', 'закупівлі', true, true);
        INSERT INTO crm."ContactChannels" ("Id", "ContactId", "Kind", "Value", "NormalizedValue")
        VALUES (8, 5, 'phone', '+380 50 111 22 33', '380501112233');
        INSERT INTO crm."CustomerExternalIdentities" ("Id", "CustomerId", "Source", "Type", "ExternalId")
        VALUES (3, 41, 'keepincrm', 'client', '100');
        INSERT INTO crm."MutationRequests" ("Id", "ActorId", "Operation", "RequestId", "PayloadHash", "CustomerPublicId", "IntentJson", "ResponseJson", "CreatedAt")
        VALUES (12, 1, 'create', '0e0f6a52-8a3b-4b8a-9f3e-6d8b1c2a3f12', 'hash', '8d1f0f43-3d4c-4c7e-9a43-0b6b0b8c1a41', '{}', '{}', '2026-09-01 08:30:00+00');
        INSERT INTO reference."Suppliers" ("Id", "Name", "IsActive", "KeepinCrmId")
        VALUES (1, 'Не указан', true, null), (9, 'Спецтекстиль, ТОВ', true, '220810');
        """;

    private async Task<long[]> Counts()
    {
        string[] tables = ["Customers", "CustomerContacts", "ContactChannels", "CustomerExternalIdentities", "MutationRequests", "Suppliers"];
        var counts = new List<long>();
        foreach (var table in tables)
            counts.Add(await Scalar<long>($"SELECT count(*) FROM counterparties.\"{table}\""));
        return [.. counts];
    }

    private async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(Connection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<T> Scalar<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(Connection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }

    private CrmDbContext Crm() => new(new DbContextOptionsBuilder<CrmDbContext>()
        .UseNpgsql(Connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", "crm")).Options);

    private ReferenceDbContext Reference() => new(new DbContextOptionsBuilder<ReferenceDbContext>()
        .UseNpgsql(Connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", ReferenceDbContext.Schema)).Options);
}
