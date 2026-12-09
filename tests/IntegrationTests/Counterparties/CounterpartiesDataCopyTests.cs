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
/// CP-001 release 1: the first Counterparties migration copies clients (crm) and suppliers (reference) with the same ids,
/// the sequences continue after them, a second run changes nothing, and the old tables stay for a rollback.
/// </summary>
[NonParallelizable]
public sealed class CounterpartiesDataCopyTests : CounterpartiesDatabaseFixture
{
    private const string CrmBeforeMove = "20261127124936_LinkQuotesToCustomerPublicId";
    private const string ReferenceBeforeMove = "20261115192314_IndexUnsentOutbox";
    private static readonly Guid Agro = Guid.Parse("8d1f0f43-3d4c-4c7e-9a43-0b6b0b8c1a41");
    private static readonly Guid Merged = Guid.Parse("1c8f5a8e-55f0-4d0e-8a77-2f3e0c7d5b57");
    private static readonly DateTimeOffset Created = new(2026, 9, 1, 8, 30, 0, TimeSpan.Zero);

    protected override bool MigrateOnSetUp => false;

    [Test]
    public async Task Copies_with_the_same_ids_continues_the_sequences_and_a_second_run_is_a_no_op()
    {
        await using (var crm = Crm())
            await crm.GetService<IMigrator>().MigrateAsync(CrmBeforeMove);
        await using (var reference = Reference())
            await reference.GetService<IMigrator>().MigrateAsync(ReferenceBeforeMove);
        await Execute(OldRows);

        await using (var crm = Crm()) await crm.Database.MigrateAsync();
        await using (var reference = Reference()) await reference.Database.MigrateAsync();
        await using (var db = Context()) await db.Database.MigrateAsync();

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

        // The identity sequence continues after the largest copied id.
        await using (var db = Context())
        {
            var next = Customer.Create("organization", "ТОВ «Новий»", null, null, new UserId(1)).Value;
            db.Customers.Add(next);
            await db.SaveChangesAsync();
            Assert.That(next.Id, Is.EqualTo(new CustomerId(58)));
        }

        // A second run of the copy (the idempotent script applied twice) adds and changes nothing.
        await Execute(InitialCounterparties.CopySql);
        await using (var db = Context()) await db.Database.MigrateAsync();
        Assert.That(await Counts(), Is.EqualTo(new[] { 3L, 1, 1, 1, 1, 2 }));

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
