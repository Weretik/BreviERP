using BuildingBlocks.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Telephony.Application.Abstractions;
using Telephony.Domain.Calls;
using Telephony.Domain.Lines;
using Telephony.Domain.Sync;

namespace Telephony.Infrastructure.Persistence;

/// <summary>The <c>telephony</c> schema: calls, internal number mappings and the sync row (TEL-001 «Data»).</summary>
public sealed class TelephonyDbContext(DbContextOptions<TelephonyDbContext> options) : DbContext(options), ITelephonyDbContext
{
    public const string Schema = "telephony";

    public DbSet<Call> Calls => Set<Call>();
    public DbSet<InternalLine> InternalLines => Set<InternalLine>();
    public DbSet<CallSync> CallSyncs => Set<CallSync>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddTypedIds(typeof(Call).Assembly);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(Schema);
        builder.ApplyConfigurationsFromAssembly(typeof(TelephonyDbContext).Assembly);
    }
}
