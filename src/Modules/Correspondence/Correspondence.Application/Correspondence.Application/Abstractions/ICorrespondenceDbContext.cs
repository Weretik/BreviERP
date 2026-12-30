namespace Correspondence.Application.Abstractions;

/// <summary>
/// Persistence port of «Листування» (MAIL-001); implemented by CorrespondenceDbContext. Queries read it without tracking.
/// </summary>
public interface ICorrespondenceDbContext
{
    DbSet<Mailbox> Mailboxes { get; }
    DbSet<Letter> Letters { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
