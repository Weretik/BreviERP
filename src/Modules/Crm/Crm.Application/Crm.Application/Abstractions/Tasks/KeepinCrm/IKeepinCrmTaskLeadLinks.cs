using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

namespace Crm.Application.Abstractions.Tasks.KeepinCrm;

/// <summary>
/// KeepinCRM client ids that are Brevi leads (<c>Lead.KeepinCrmClientId</c>, TSK-002 R-03), asked only for the ids that are
/// not clients. One batched call for the whole import, never per task; ids that are no lead are missing from the answer.
/// </summary>
public interface IKeepinCrmTaskLeadLinks
{
    Task<IReadOnlyDictionary<long, KeepinCrmTaskLink>> FindAsync(IReadOnlyCollection<long> keepinClientIds,
        CancellationToken cancellationToken);
}
