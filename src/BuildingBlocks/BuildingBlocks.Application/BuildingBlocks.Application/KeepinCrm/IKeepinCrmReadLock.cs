namespace BuildingBlocks.Application.KeepinCrm;

/// <summary>
/// One KeepinCRM read run at a time across every module and Cloud Run instance (database rules 4): the deal, task, client,
/// supplier and lead imports share one PostgreSQL advisory lock, held from the first KeepinCRM page to the save, so
/// together they stay under KeepinCRM's 100 requests a minute per key. Null when another run holds it.
/// </summary>
public interface IKeepinCrmReadLock
{
    Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken);
}
