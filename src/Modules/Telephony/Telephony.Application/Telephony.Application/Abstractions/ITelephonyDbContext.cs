namespace Telephony.Application.Abstractions;

/// <summary>Persistence port of «Дзвінки» (TEL-001); implemented by TelephonyDbContext. Queries read it without tracking.</summary>
public interface ITelephonyDbContext
{
    DbSet<Call> Calls { get; }
    DbSet<InternalLine> InternalLines { get; }
    DbSet<CallSync> CallSyncs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
