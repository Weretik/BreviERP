using System.Text.Json;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Counterparties.Infrastructure.Persistence.Configurations.CustomerTimeline;

/// <summary>Table <c>counterparties.CustomerChanges</c>: the card's history, changed fields as <c>jsonb</c> (CP-002 R-06).</summary>
public sealed class CustomerChangeConfiguration : IEntityTypeConfiguration<CustomerChange>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<CustomerChange> b)
    {
        b.ToTable("CustomerChanges");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasConversion(x => x.Value, x => new CustomerChangeId(x)).ValueGeneratedOnAdd();
        b.Property(x => x.CustomerId).HasConversion(x => x.Value, x => new CustomerId(x));
        b.Property(x => x.Action).HasMaxLength(40).IsRequired();
        b.Property(x => x.Subject).HasMaxLength(CustomerChange.SubjectMaxLength);
        b.Property(x => x.Changes)
            .HasColumnType("jsonb")
            .HasConversion(
                changes => JsonSerializer.Serialize(changes, Json),
                json => JsonSerializer.Deserialize<CustomerFieldChange[]>(json, Json) ?? Array.Empty<CustomerFieldChange>(),
                new ValueComparer<IReadOnlyList<CustomerFieldChange>>(
                    (a, c) => a!.SequenceEqual(c!),
                    changes => changes.Aggregate(0, (hash, change) => HashCode.Combine(hash, change)),
                    changes => changes.ToArray()))
            .IsRequired();
        // Database rules 3: the card reads one client's lines newest first.
        b.HasIndex(x => new { x.CustomerId, x.OccurredAt, x.Id }).IsDescending(false, true, true);
    }
}
