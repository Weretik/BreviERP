using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IntegrationTests.Counterparties.Customers.Names;

/// <summary>AddCustomerNames turns the requisites the cards already have into primary legal entities (CP-004 R-01).</summary>
[NonParallelizable]
public sealed class CustomerNamesMigrationTests : CounterpartiesDatabaseFixture
{
    protected override bool MigrateOnSetUp => false;

    [Test]
    public async Task Requisites_of_a_card_become_its_primary_entity()
    {
        await using var db = Context();
        var migrations = db.Database.GetMigrations().ToList();
        var before = migrations[migrations.FindIndex(x => x.EndsWith("_AddCustomerNames", StringComparison.Ordinal)) - 1];
        await db.GetService<IMigrator>().MigrateAsync(before);
        await db.Database.ExecuteSqlRawAsync(Rows);

        await db.Database.MigrateAsync();

        var entities = await db.Customers.AsNoTracking().SelectMany(x => x.LegalEntities)
            .Select(x => new { x.Name, x.TaxCode, x.IsPrimary }).OrderBy(x => x.Name).ToListAsync();
        Assert.That(entities.Select(x => (x.Name, x.TaxCode, x.IsPrimary)), Is.EqualTo(new[]
        {
            ("ТОВ «Агро»", (string?)"12345678", true),
            ("ФОП Коваль", "87654321", true),
        }));
    }

    private const string Rows = """
        INSERT INTO counterparties."Customers"
            ("PublicId", "Kind", "DisplayName", "NormalizedName", "LegalName", "TaxIdentity", "OwnerId", "Active",
             "Revision", "CreatedAt", "UpdatedAt")
        VALUES
            (gen_random_uuid(), 'organization', 'Агро', 'агро', 'ТОВ «Агро»', '12345678', 1, true, 1, now(), now()),
            (gen_random_uuid(), 'organization', 'ФОП Коваль', 'фоп коваль', NULL, '87654321', 1, true, 1, now(), now()),
            (gen_random_uuid(), 'organization', 'Без реквізитів', 'без реквізитів', NULL, NULL, 1, true, 1, now(), now());
        """;
}
