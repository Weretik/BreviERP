namespace Deals.Application.Features.Stages.Commands.SaveDealStages;

/// <summary>«Етапи угод»: the whole ordered list as typed (DEAL-003 R-06).</summary>
public sealed record SaveDealStagesCommand(IReadOnlyList<string> Names) : ICommand<Result<DealStagesDto>>;

/// <summary>The saved list of stages, in order.</summary>
public sealed record DealStagesDto(IReadOnlyList<string> Names);
