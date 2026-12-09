namespace Deals.Application.Abstractions.KeepinCrm;

/// <summary>
/// One KeepinCRM deal import at a time (database rules 4): a PostgreSQL advisory lock held from the first KeepinCRM page
/// to the save. Null when another import holds it.
/// </summary>
public interface IKeepinCrmImportLock
{
    Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken);
}
