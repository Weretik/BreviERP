using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Application.Outbox;
using BuildingBlocks.Infrastructure.Outbox;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Suppliers;
using Counterparties.Infrastructure.Persistence.Configurations.Customers;

namespace Counterparties.Infrastructure.Persistence;

/// <summary>
/// Schema <c>counterparties</c>: clients with their contacts, channels, external identities, notes, history and mutation journal, and
/// suppliers (CP-001). Its first migration copies them from crm and reference with the same ids.
/// </summary>
public sealed class CounterpartiesDbContext(DbContextOptions<CounterpartiesDbContext> options) : DbContext(options)
{
    public const string Schema = "counterparties";

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerContact> Contacts => Set<CustomerContact>();
    public DbSet<CustomerMutationRecord> MutationRequests => Set<CustomerMutationRecord>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddTypedIds(typeof(Customer).Assembly);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(Schema);
        builder.AddTrigramSearch();
        builder.ApplyConfigurationsFromAssembly(typeof(CounterpartiesDbContext).Assembly);
        builder.AddOutbox();
    }
}
