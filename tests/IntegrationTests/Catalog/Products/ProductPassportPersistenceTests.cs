using Ardalis.Specification.EntityFrameworkCore;
using BuildingBlocks.Domain.Identifiers.Products;
using Catalog.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Catalog.Application.Features.Product.Queries.GetProductOverviewPage;
using Catalog.Application.Features.Product.Queries.GetProductMediaUsages;
using Catalog.Application.Features.Product.Shared.Passports;
using Catalog.Infrastructure.Persistence;
using Catalog.Domain.Products.Enums;
using Catalog.Domain.Products.ValueObjects;

namespace IntegrationTests.Catalog.Products;

/// <summary>Model passports on PostgreSQL (CAT-020): the column, the auto-link query, usages and the list flag.</summary>
[NonParallelizable]
public sealed class ProductPassportPersistenceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
    private string _databaseName = null!;
    private string _testConnectionString = null!;
    private string _maintenanceConnectionString = null!;

    [OneTimeSetUp]
    public async Task CreateTestDatabase()
    {
        var baseConnectionString = Environment.GetEnvironmentVariable("BREVIERP_CATALOG_TEST_CONNECTION");
        Assert.That(baseConnectionString, Is.Not.Null.And.Not.Empty,
            "Set BREVIERP_CATALOG_TEST_CONNECTION to a PostgreSQL connection string with CREATE DATABASE permission.");
        _databaseName = $"brevierp_product_passports_{Guid.NewGuid():N}";
        var builder = new NpgsqlConnectionStringBuilder(baseConnectionString);
        _maintenanceConnectionString = new NpgsqlConnectionStringBuilder(builder.ConnectionString) { Database = "postgres" }.ConnectionString;
        builder.Database = _databaseName;
        _testConnectionString = builder.ConnectionString;
        await using var connection = new NpgsqlConnection(_maintenanceConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{_databaseName}\"", connection);
        await command.ExecuteNonQueryAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    [OneTimeTearDown]
    public async Task DropTestDatabase()
    {
        if (string.IsNullOrWhiteSpace(_databaseName) || string.IsNullOrWhiteSpace(_maintenanceConnectionString)) return;
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(_maintenanceConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    [Test]
    public async Task Passport_is_saved_found_by_article_numbers_and_reported_as_a_usage()
    {
        await using (var db = CreateContext())
        {
            db.Products.Add(Model(951, "MOD-951", "246", "247"));
            db.Products.Add(Model(952, "MOD-952", "600", "601"));
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            var products = await Query(db, new ProductsForPassportSpec([951])).ToListAsync();
            products.Single().AttachPassport(new MediaFileId(70), Now).ThrowIfFailure();
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            var owners = await Query(db, new SewingModelsBySkuSpec(["246", "601", "999"])).ToListAsync();
            var row = await Query(db, new ProductPassportRowSpec(951)).SingleAsync();
            var usages = await Query(db, new ProductMediaUsagesSpec([70])).ToListAsync();
            var overview = await Query(db, new ProductOverviewSpec(ProductType.Sewing, [951, 952])).ToListAsync();

            Assert.Multiple(() =>
            {
                Assert.That(owners.Select(x => (x.ProductId, x.Skus.Single())).OrderBy(x => x.ProductId),
                    Is.EqualTo(new[] { (951, "246"), (952, "601") }));
                Assert.That(owners.Single(x => x.ProductId == 951).PassportMediaFileId, Is.EqualTo(new MediaFileId(70)));
                Assert.That(row.PassportMediaFileId, Is.EqualTo(new MediaFileId(70)));
                Assert.That(usages.Select(x => x.Id.Value), Is.EqualTo(new[] { 951 }));
                Assert.That(overview.Single(x => x.Id == 951).HasPassport, Is.True);
                Assert.That(overview.Single(x => x.Id == 952).HasPassport, Is.False);
            });
        }
    }

    private static Product Model(int id, string code, params string[] skus)
    {
        var product = Product.Create(new ProductId(id), $"Модель {id}", $"Модель {id}",
            ProductSlug.Create($"model-{id}").Value, ProductType.Sewing, Now).Value;
        product.SetModelCode(code, Now).ThrowIfFailure();
        foreach (var sku in skus)
            product.AddArticle(SewingArticle.Create(new ArticleId(0), product.Id, sku).Value, Now).ThrowIfFailure();
        return product;
    }

    private static IQueryable<Product> Query(CatalogDbContext db, Ardalis.Specification.ISpecification<Product> spec)
        => SpecificationEvaluator.Default.GetQuery(db.Products.AsQueryable(), spec);

    private static IQueryable<T> Query<T>(CatalogDbContext db, Ardalis.Specification.ISpecification<Product, T> spec)
        => SpecificationEvaluator.Default.GetQuery(db.Products.AsQueryable(), spec);

    private CatalogDbContext CreateContext()
        => new(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(_testConnectionString).Options);
}
