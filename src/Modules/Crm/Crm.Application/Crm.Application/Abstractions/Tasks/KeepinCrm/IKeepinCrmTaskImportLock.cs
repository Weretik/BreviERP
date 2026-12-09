namespace Crm.Application.Abstractions.Tasks.KeepinCrm;

/// <summary>
/// One KeepinCRM task import at a time (TSK-002 R-06, database rules 4): a PostgreSQL advisory lock held from the first
/// KeepinCRM page to the save. Null when another import holds it.
/// </summary>
public interface IKeepinCrmTaskImportLock
{
    Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken);
}
