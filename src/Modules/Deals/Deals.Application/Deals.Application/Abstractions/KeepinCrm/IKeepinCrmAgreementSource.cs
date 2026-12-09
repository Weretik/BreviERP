using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;

namespace Deals.Application.Abstractions.KeepinCrm;

/// <summary>
/// Reads every KeepinCRM agreement («угода»), archived ones too, page by page (GET /agreements). A failure of KeepinCRM
/// is a result, never an exception, so the import changes nothing in Brevi.
/// </summary>
public interface IKeepinCrmAgreementSource
{
    Task<KeepinCrmAgreementsResult> GetAllAsync(CancellationToken cancellationToken);
}
