using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Counterparties.Domain.Suppliers;
using Counterparties.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.TestSupport;

/// <summary>Suppliers for the catalogue and pricing tests: they live in «Контрагенти» since CP-001.</summary>
internal static class CounterpartiesTestData
{
    public static CounterpartiesDbContext Context(string connection) => new(new DbContextOptionsBuilder<CounterpartiesDbContext>()
        .UseNpgsql(connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", CounterpartiesDbContext.Schema)).Options);

    /// <summary>Creates the counterparties schema and adds the suppliers whose names are not there yet, with the next ids.</summary>
    public static async Task SeedSuppliersAsync(string connection, params string[] names)
    {
        await using var db = Context(connection);
        await db.Database.MigrateAsync();
        var stored = await db.Suppliers.ToListAsync();
        var next = stored.Count == 0 ? 0 : stored.Max(x => x.Id.Value);
        var existing = stored.Select(x => x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names.Where(x => !existing.Contains(x)))
            db.Suppliers.Add(Supplier.Create(new SupplierId(++next), name).Value);
        await db.SaveChangesAsync();
    }
}
