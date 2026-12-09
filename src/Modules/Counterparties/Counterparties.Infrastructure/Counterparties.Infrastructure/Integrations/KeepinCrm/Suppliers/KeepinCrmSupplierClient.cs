using BuildingBlocks.Infrastructure.KeepinCrm;
using Counterparties.Application.Abstractions.Suppliers.KeepinCrm;
using Counterparties.Domain.Suppliers;
using Microsoft.Extensions.Options;

namespace Counterparties.Infrastructure.Integrations.KeepinCrm.Suppliers;

/// <summary>
/// GET suppliers?page=N through the shared <see cref="KeepinCrmPageClient"/>, page by page as the sheet script did: a
/// short page is the last one. A failed page is <see cref="KeepinCrmUnavailableException"/> with its Ukrainian reason.
/// </summary>
internal sealed class KeepinCrmSupplierClient(KeepinCrmPageClient keepin, IOptions<KeepinCrmOptions> options)
    : IKeepinCrmSupplierSource
{
    public async Task<IReadOnlyList<KeepinCrmSupplierSnapshot>> GetAllAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var all = new List<KeepinCrmSupplierSnapshot>();
        for (var page = 1; page <= settings.MaxPages; page++)
        {
            var read = await keepin.GetAsync($"suppliers?page={page}", cancellationToken);
            if (!read.IsAvailable) throw new KeepinCrmUnavailableException(read.Failure!);

            var rows = KeepinCrmSupplierParser.CountRows(read.Payload);
            if (rows == 0)
                break;

            all.AddRange(KeepinCrmSupplierParser.ParsePage(read.Payload));
            if (rows < settings.PageSize)
                break;
        }

        return all;
    }
}
