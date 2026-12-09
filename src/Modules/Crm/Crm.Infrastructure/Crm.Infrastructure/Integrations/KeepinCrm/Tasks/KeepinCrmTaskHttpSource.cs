using BuildingBlocks.Infrastructure.KeepinCrm;
using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;
using Microsoft.Extensions.Options;

namespace Crm.Infrastructure.Integrations.KeepinCrm.Tasks;

/// <summary>
/// GET tasks?page=N through the shared <see cref="KeepinCrmPageClient"/> until pagination.total_pages (TSK-002 R-01).
/// Any failure is an «unavailable» result and nothing is written.
/// </summary>
internal sealed class KeepinCrmTaskHttpSource(KeepinCrmPageClient keepin, IOptions<KeepinCrmTaskOptions> options)
    : IKeepinCrmTaskSource
{
    public async Task<KeepinCrmTasksResult> GetAllAsync(CancellationToken cancellationToken)
    {
        var maxPages = options.Value.TaskMaxPages;
        var all = new List<KeepinCrmTask>();
        for (var page = 1; page <= maxPages; page++)
        {
            var read = await keepin.GetAsync($"tasks?page={page}", cancellationToken);
            if (!read.IsAvailable) return KeepinCrmTasksResult.Unavailable(read.Failure!);

            var parsed = KeepinCrmTaskParser.ParsePage(read.Payload);
            all.AddRange(parsed.Tasks);
            if (parsed.Rows == 0 || page >= (parsed.TotalPages ?? page))
                return KeepinCrmTasksResult.Success(all);
        }

        return KeepinCrmTasksResult.Unavailable(
            $"KeepinCRM має більше ніж {maxPages} сторінок завдань. {KeepinCrmPageClient.Unchanged}");
    }
}
