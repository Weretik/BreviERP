using BuildingBlocks.Application.KeepinCrm;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.KeepinCrm;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;

namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients;

/// <summary>The KeepinCRM client sync under the shared KeepinCRM read lock: another KeepinCRM run in progress is 409.</summary>
public sealed class SyncKeepinCrmClientsHandler(KeepinCrmClientSync sync, IKeepinCrmReadLock readLock)
    : ICommandHandler<SyncKeepinCrmClientsCommand, Result<KeepinCrmClientSyncResult>>
{
    public async ValueTask<Result<KeepinCrmClientSyncResult>> Handle(
        SyncKeepinCrmClientsCommand command,
        CancellationToken cancellationToken)
    {
        await using var held = await readLock.TryAcquireAsync(cancellationToken);
        if (held is null) return Result.Conflict(KeepinCrmReadRun.AlreadyRunning);

        try
        {
            return Result.Success(await sync.RunAsync(command.DryRun, command.RemoveUnlinked, cancellationToken));
        }
        catch (KeepinCrmClientsUnavailableException error)
        {
            return Result.Unavailable(error.Message);
        }
    }
}
