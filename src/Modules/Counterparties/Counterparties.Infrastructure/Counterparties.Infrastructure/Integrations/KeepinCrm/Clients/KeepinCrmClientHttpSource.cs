using BuildingBlocks.Infrastructure.KeepinCrm;
using Counterparties.Application.Abstractions.Customers.KeepinCrm;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;
using Microsoft.Extensions.Options;

namespace Counterparties.Infrastructure.Integrations.KeepinCrm.Clients;

/// <summary>
/// GET clients?page=N&amp;q[lead_false]=true through the shared <see cref="KeepinCrmPageClient"/>, until
/// pagination.total_pages. A failed page is <see cref="KeepinCrmClientsUnavailableException"/> with its Ukrainian reason.
/// </summary>
internal sealed class KeepinCrmClientHttpSource(KeepinCrmPageClient keepin, IOptions<KeepinCrmOptions> options)
    : IKeepinCrmClientSource
{
    public async Task<IReadOnlyList<KeepinCrmClientSnapshot>> GetAllAsync(CancellationToken cancellationToken)
    {
        var maxPages = options.Value.ClientMaxPages;
        var all = new List<KeepinCrmClientSnapshot>();
        for (var page = 1; page <= maxPages; page++)
        {
            var read = await keepin.GetAsync($"clients?page={page}&q%5Blead_false%5D=true", cancellationToken);
            if (!read.IsAvailable) throw new KeepinCrmClientsUnavailableException(read.Failure!);

            var parsed = KeepinCrmClientParser.ParsePage(read.Payload);
            all.AddRange(parsed.Clients);
            if (parsed.Rows == 0 || page >= (parsed.TotalPages ?? page))
                return all;
        }

        throw new KeepinCrmClientsUnavailableException(
            $"KeepinCRM має більше ніж {maxPages} сторінок клієнтів. {KeepinCrmPageClient.Unchanged}");
    }
}
