namespace Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm;

/// <summary>
/// «Оновити з KeepinCRM» on «Угоди» (DEAL-001 R-01): reads every KeepinCRM agreement and adds or refreshes the deals,
/// matched by the agreement id. Temporary: removed with KeepinCRM.
/// </summary>
public sealed record ImportDealsFromKeepinCrmCommand : ICommand<Result<ImportDealsFromKeepinCrmResponse>>;
