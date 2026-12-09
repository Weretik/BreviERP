using Microsoft.Extensions.Options;
using Crm.Application.Abstractions.Customers.KeepinCrm;
using Crm.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;

namespace Crm.Infrastructure.Integrations.KeepinCrm;

/// <summary>GET {BaseUrl}clients?page=N&amp;q[lead_false]=true with header X-Auth-Token, until pagination.total_pages.</summary>
internal sealed class KeepinCrmClientHttpSource(HttpClient http, IOptions<KeepinCrmClientOptions> options)
    : IKeepinCrmClientSource
{
    public async Task<IReadOnlyList<KeepinCrmClientSnapshot>> GetAllAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var apiKey = KeepinCrmPageReader.ApiKey(settings);
        var baseUrl = KeepinCrmPageReader.BaseUrl(settings);
        var all = new List<KeepinCrmClientSnapshot>();
        for (var page = 1; page <= settings.ClientMaxPages; page++)
        {
            var url = new Uri($"{baseUrl}clients?page={page}&q%5Blead_false%5D=true");
            var parsed = KeepinCrmClientParser.ParsePage(await KeepinCrmPageReader.GetAsync(http, url, apiKey, cancellationToken));
            all.AddRange(parsed.Clients);
            if (parsed.Rows == 0 || page >= (parsed.TotalPages ?? page))
                return all;
        }

        throw new KeepinCrmClientsUnavailableException(
            $"KeepinCRM має більше ніж {settings.ClientMaxPages} сторінок клієнтів. Дані в Brevi не змінено.");
    }
}
