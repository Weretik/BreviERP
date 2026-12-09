using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

namespace Crm.Application.Abstractions.Tasks.KeepinCrm;

/// <summary>
/// What a KeepinCRM client id is in Brevi (TSK-002 R-03): a client of «Клієнти» first, else a lead with that KeepinCRM
/// id. One batched call for the whole import, never per task; ids that are neither are missing from the answer.
/// </summary>
public interface IKeepinCrmTaskLinks
{
    Task<IReadOnlyDictionary<long, KeepinCrmTaskLink>> FindAsync(IReadOnlyCollection<long> keepinClientIds,
        CancellationToken cancellationToken);
}
