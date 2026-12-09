using Microsoft.Extensions.Options;
using Crm.Application.Abstractions.Customers.KeepinCrm;
using Crm.Application.Abstractions.Leads;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// GET {BaseUrl}clients?page=N&amp;q[lead_true]=true (LEAD-001 R-16): KeepinCRM keeps leads among its clients with the
/// lead flag; the clients sync reads the others with q[lead_false]=true.
/// </summary>
internal sealed class KeepinCrmLeadHttpSource(HttpClient http, IOptions<KeepinCrmClientOptions> options)
    : IKeepinCrmLeadSource
{
    public async Task<IReadOnlyList<LeadKeepinCard>> GetAllAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var apiKey = KeepinCrmPageReader.ApiKey(settings);
        var baseUrl = KeepinCrmPageReader.BaseUrl(settings);
        var all = new List<LeadKeepinCard>();
        for (var page = 1; page <= settings.ClientMaxPages; page++)
        {
            var url = new Uri($"{baseUrl}clients?page={page}&q%5Blead_true%5D=true");
            var parsed = KeepinCrmLeadParser.ParsePage(await KeepinCrmPageReader.GetAsync(http, url, apiKey, cancellationToken));
            all.AddRange(parsed.Leads);
            if (parsed.Rows == 0 || page >= (parsed.TotalPages ?? page))
                return all;
        }

        throw new KeepinCrmClientsUnavailableException(
            $"KeepinCRM має більше ніж {settings.ClientMaxPages} сторінок лідів. Дані в Brevi не змінено.");
    }
}
