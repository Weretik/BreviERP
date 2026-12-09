using BuildingBlocks.Infrastructure.KeepinCrm;
using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;
using Microsoft.Extensions.Options;

namespace Deals.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// GET agreements?page=N through the shared <see cref="KeepinCrmPageClient"/> until pagination.total_pages: every
/// agreement, archived ones too. Any failure is an «unavailable» result and nothing is written.
/// </summary>
internal sealed class KeepinCrmAgreementHttpSource(KeepinCrmPageClient keepin, IOptions<KeepinCrmDealOptions> options)
    : IKeepinCrmAgreementSource
{
    public async Task<KeepinCrmAgreementsResult> GetAllAsync(CancellationToken cancellationToken)
    {
        var maxPages = options.Value.AgreementMaxPages;
        var all = new List<KeepinCrmAgreement>();
        for (var page = 1; page <= maxPages; page++)
        {
            var read = await keepin.GetAsync($"agreements?page={page}", cancellationToken);
            if (!read.IsAvailable) return KeepinCrmAgreementsResult.Unavailable(read.Failure!);

            var parsed = KeepinCrmAgreementParser.ParsePage(read.Payload);
            all.AddRange(parsed.Agreements);
            if (parsed.Rows == 0 || page >= (parsed.TotalPages ?? page))
                return KeepinCrmAgreementsResult.Success(all);
        }

        return KeepinCrmAgreementsResult.Unavailable(
            $"KeepinCRM має більше ніж {maxPages} сторінок угод. {KeepinCrmPageClient.Unchanged}");
    }
}
