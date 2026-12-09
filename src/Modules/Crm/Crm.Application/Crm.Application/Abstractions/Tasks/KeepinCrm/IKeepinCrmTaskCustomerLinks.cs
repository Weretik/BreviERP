using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

namespace Crm.Application.Abstractions.Tasks.KeepinCrm;

/// <summary>
/// KeepinCRM client ids that are clients of «Клієнти» (TSK-002 R-03), read through Counterparties.Contracts. One batched
/// call for the whole import, never per task; ids that are not clients are missing from the answer.
/// </summary>
public interface IKeepinCrmTaskCustomerLinks
{
    Task<IReadOnlyDictionary<long, KeepinCrmTaskLink>> FindAsync(IReadOnlyCollection<long> keepinClientIds,
        CancellationToken cancellationToken);
}
