using BuildingBlocks.Infrastructure.Database;
using Deals.Application.Abstractions;
using Deals.Domain.Deals;
using Microsoft.EntityFrameworkCore;

namespace Deals.Infrastructure.Persistence;

/// <summary>The <c>deals</c> schema: deals and their lines (DEAL-001 «Data»).</summary>
public sealed class DealsDbContext(DbContextOptions<DealsDbContext> options) : DbContext(options), IDealsDbContext
{
    public const string Schema = "deals";

    public DbSet<Deal> Deals => Set<Deal>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddTypedIds(typeof(Deal).Assembly);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(Schema);
        builder.AddTrigramSearch();
        builder.ApplyConfigurationsFromAssembly(typeof(DealsDbContext).Assembly);
    }
}
