using BuildingBlocks.Infrastructure.KeepinCrm;
using Crm.Application.Abstractions.Leads;
using Crm.Domain.Leads.ValueObjects;
using Microsoft.Extensions.Options;

namespace Crm.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// GET clients?page=N&amp;q[lead_true]=true through the shared <see cref="KeepinCrmPageClient"/> (LEAD-001 R-16):
/// KeepinCRM keeps leads among its clients with the lead flag; the clients sync reads the others with q[lead_false]=true.
/// </summary>
internal sealed class KeepinCrmLeadHttpSource(KeepinCrmPageClient keepin, IOptions<KeepinCrmLeadOptions> options)
    : IKeepinCrmLeadSource
{
    public async Task<IReadOnlyList<LeadKeepinCard>> GetAllAsync(CancellationToken cancellationToken)
    {
        var maxPages = options.Value.ClientMaxPages;
        var all = new List<LeadKeepinCard>();
        for (var page = 1; page <= maxPages; page++)
        {
            var read = await keepin.GetAsync($"clients?page={page}&q%5Blead_true%5D=true", cancellationToken);
            if (!read.IsAvailable) throw new KeepinCrmLeadsUnavailableException(read.Failure!);

            var parsed = KeepinCrmLeadParser.ParsePage(read.Payload);
            all.AddRange(parsed.Leads);
            if (parsed.Rows == 0 || page >= (parsed.TotalPages ?? page))
                return all;
        }

        throw new KeepinCrmLeadsUnavailableException(
            $"KeepinCRM має більше ніж {maxPages} сторінок лідів. {KeepinCrmPageClient.Unchanged}");
    }
}
