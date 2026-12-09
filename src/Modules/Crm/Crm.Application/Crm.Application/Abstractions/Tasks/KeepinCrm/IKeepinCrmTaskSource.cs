using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

namespace Crm.Application.Abstractions.Tasks.KeepinCrm;

/// <summary>
/// Reads every KeepinCRM task page by page (GET /tasks, TSK-002 R-01). A failure of KeepinCRM is a result, never an
/// exception, so the import changes nothing in Brevi.
/// </summary>
public interface IKeepinCrmTaskSource
{
    Task<KeepinCrmTasksResult> GetAllAsync(CancellationToken cancellationToken);
}
