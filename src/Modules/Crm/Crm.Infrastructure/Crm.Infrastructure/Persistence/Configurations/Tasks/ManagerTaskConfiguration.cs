using Crm.Domain.Leads.Identifiers;
using BuildingBlocks.Infrastructure.Database;
using Crm.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace Crm.Infrastructure.Persistence.Configurations.Tasks;

public sealed class ManagerTaskConfiguration : IEntityTypeConfiguration<ManagerTask>
{
    public void Configure(EntityTypeBuilder<ManagerTask> b)
    {
        b.ToTable("ManagerTasks", t =>
        {
            t.HasCheckConstraint("CK_ManagerTasks_Version", "\"Version\" > 0");
            t.HasCheckConstraint("CK_ManagerTasks_Completed",
                "(\"Status\" = 'Done' AND \"CompletedAt\" IS NOT NULL) OR (\"Status\" <> 'Done' AND \"CompletedAt\" IS NULL)");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasConversion(x => x.Value, x => new ManagerTaskId(x)).ValueGeneratedOnAdd();
        b.Property(x => x.Title).HasMaxLength(ManagerTaskLimits.TitleMaxLength);
        b.Property(x => x.Description).HasMaxLength(ManagerTaskLimits.DescriptionMaxLength);
        b.Property(x => x.AssigneeName).HasMaxLength(ManagerTaskLimits.NameMaxLength);
        b.Property(x => x.AuthorName).HasMaxLength(ManagerTaskLimits.NameMaxLength);
        b.Property(x => x.CustomerName).HasMaxLength(ManagerTaskLimits.NameMaxLength);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Version).IsConcurrencyToken();

        b.HasIndex(x => new { x.AssigneeUserId, x.Status, x.DueAt });
        b.HasIndex(x => new { x.Status, x.DueAt });
        b.HasIndex(x => x.CompletedAt);
        b.HasIndex(x => new { x.CustomerPublicId, x.CreatedAt });
        b.HasSearchText(nameof(ManagerTask.Title), nameof(ManagerTask.CustomerName), nameof(ManagerTask.AssigneeName));
        b.Property(x => x.IsLeadCall).HasDefaultValue(false);
        // The lead a task is about (LEAD-001 R-08, правка 74), without a foreign key: tasks never block leads.
        b.HasIndex(x => new { x.LeadId, x.Status });
        // TSK-002: a KeepinCRM task becomes at most one task; a repeated or racing import cannot add it twice.
        b.HasIndex(x => x.KeepinCrmTaskId).IsUnique().HasFilter("\"KeepinCrmTaskId\" IS NOT NULL");

        // A Crm customer by its public id, without a foreign key: the KeepinCRM sync may replace customers.
        b.HasMany(x => x.Steps).WithOne().HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Steps).HasField("_steps").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasMany(x => x.NewEvents).WithOne().HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.NewEvents).HasField("_newEvents").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
