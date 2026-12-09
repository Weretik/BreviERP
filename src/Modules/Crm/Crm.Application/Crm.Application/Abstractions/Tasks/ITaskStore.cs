using Crm.Domain.Tasks;

namespace Crm.Application.Abstractions.Tasks;

/// <summary>Persistence port of manager tasks; implemented by the Crm DbContext.</summary>
public interface ITaskStore
{
    DbSet<ManagerTask> ManagerTasks { get; }

    /// <summary>The history of tasks for reading; a line is written only by its task and never loaded with it.</summary>
    IQueryable<ManagerTaskEvent> ManagerTaskEvents { get; }

    /// <summary>Saves; a stale <see cref="ManagerTask.Version"/> throws <see cref="DbUpdateConcurrencyException"/>.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
