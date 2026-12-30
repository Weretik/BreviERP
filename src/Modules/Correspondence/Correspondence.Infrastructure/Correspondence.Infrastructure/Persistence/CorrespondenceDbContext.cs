using BuildingBlocks.Application.Outbox;
using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.Outbox;
using Correspondence.Application.Abstractions;
using Correspondence.Domain.Letters;
using Correspondence.Domain.Mailboxes;
using Microsoft.EntityFrameworkCore;

namespace Correspondence.Infrastructure.Persistence;

/// <summary>The <c>correspondence</c> schema: mailboxes, letters with their parts, and the outbox (MAIL-001 «Data»).</summary>
public sealed class CorrespondenceDbContext(DbContextOptions<CorrespondenceDbContext> options)
    : DbContext(options), ICorrespondenceDbContext
{
    public const string Schema = "correspondence";

    public DbSet<Mailbox> Mailboxes => Set<Mailbox>();
    public DbSet<Letter> Letters => Set<Letter>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddTypedIds(typeof(Letter).Assembly);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(Schema);
        builder.AddTrigramSearch();
        builder.AddOutbox();
        builder.ApplyConfigurationsFromAssembly(typeof(CorrespondenceDbContext).Assembly);
    }
}
