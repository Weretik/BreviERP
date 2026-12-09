using Microsoft.Extensions.Logging;
using Crm.Application.Features.Leads.Commands.SyncLeads;

namespace Host.Seed.Jobs.Tasks.Keepin;

/// <summary>
/// KeepinCRM leads → «Ліди», the KeepinCRM half of «Синхронізувати зараз» (LEAD-001 R-16). Upserts by the KeepinCRM id,
/// links a lead with the same company, never touches the calling work. KeepinCRM that cannot be read changes nothing
/// and fails the step.
/// </summary>
internal sealed class KeepinLeadsTaskRunner : IScheduledTaskRunner
{
    public string Key => "keepin-leads";

    public async Task<string> RunAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
    {
        var value = (await services.SendAsync(new SyncLeadsCommand(Sheet: false, Keepin: true), cancellationToken)).Keepin!;
        logger.LogInformation(
            "KeepinCRM leads received {Received}; added {Added}, linked {Linked}, updated {Updated}, skipped {Skipped}",
            value.Received, value.Added, value.Linked, value.Updated, value.Skipped);
        return $"Лідів KeepinCRM {value.Received}: додано {value.Added}, зв'язано {value.Linked}, оновлено {value.Updated}, пропущено {value.Skipped}.";
    }
}
