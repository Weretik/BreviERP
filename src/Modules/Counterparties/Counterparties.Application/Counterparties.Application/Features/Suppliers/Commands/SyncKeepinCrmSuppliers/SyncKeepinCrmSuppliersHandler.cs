using BuildingBlocks.Application.KeepinCrm;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Application.Abstractions.Suppliers.KeepinCrm;

namespace Counterparties.Application.Features.Suppliers.Commands.SyncKeepinCrmSuppliers;

/// <summary>The KeepinCRM supplier sync under the shared KeepinCRM read lock: another KeepinCRM run in progress is 409.</summary>
public sealed class SyncKeepinCrmSuppliersHandler(KeepinCrmSupplierSync sync, IKeepinCrmReadLock readLock)
    : ICommandHandler<SyncKeepinCrmSuppliersCommand, Result<KeepinCrmSupplierSyncResult>>
{
    public async ValueTask<Result<KeepinCrmSupplierSyncResult>> Handle(
        SyncKeepinCrmSuppliersCommand command,
        CancellationToken cancellationToken)
    {
        await using var held = await readLock.TryAcquireAsync(cancellationToken);
        if (held is null) return Result.Conflict(KeepinCrmReadRun.AlreadyRunning);

        try
        {
            return Result.Success(await sync.RunAsync(cancellationToken));
        }
        catch (KeepinCrmUnavailableException error)
        {
            return Result.Unavailable(error.Message);
        }
    }
}
