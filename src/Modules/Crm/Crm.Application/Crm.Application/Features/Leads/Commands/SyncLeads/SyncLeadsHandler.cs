using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Sync;

namespace Crm.Application.Features.Leads.Commands.SyncLeads;

/// <summary>
/// Each source runs in its own transaction, so a failure of one does not stop the other (R-16). A sheet failure is the
/// answer even when KeepinCRM was read; a KeepinCRM failure after a good sheet run is reported in <c>keepin.error</c>.
/// </summary>
public sealed class SyncLeadsHandler(LeadSheetSync sheet, LeadKeepinImport keepin, TimeProvider clock)
    : ICommandHandler<SyncLeadsCommand, Result<LeadSyncResponse>>
{
    public async ValueTask<Result<LeadSyncResponse>> Handle(SyncLeadsCommand command, CancellationToken cancellationToken)
    {
        var fromSheet = command.Sheet ? await sheet.RunAsync(cancellationToken) : null;
        var fromKeepin = command.Keepin ? await keepin.RunAsync(cancellationToken) : null;
        if (fromSheet is { IsSuccess: false }) return fromSheet;
        if (fromKeepin is { IsSuccess: false } && fromSheet is null)
            return fromKeepin.Map(_ => default(LeadSyncResponse)!);

        var keepinPart = fromKeepin switch
        {
            null => null,
            { IsSuccess: true } => fromKeepin.Value,
            _ => new LeadKeepinSyncResponse(0, 0, 0, 0, 0, null, string.Join(" ", fromKeepin.Errors)),
        };
        return Result.Success((fromSheet?.Value ?? new LeadSyncResponse(0, 0, 0, 0, 0, clock.GetUtcNow(), 0, null))
            with { Keepin = keepinPart });
    }
}
