namespace Telephony.Application.Abstractions;

/// <summary>The one row of where «Дзвінки Binotel» stopped, tracked; never saves on its own.</summary>
public interface ICallSyncRepository
{
    /// <summary>The row, or null before the first run.</summary>
    Task<CallSync?> GetAsync(CancellationToken cancellationToken);

    void Add(CallSync sync);
}
