namespace Deals.Application.Features.Deals.Commands.DeleteDeal;

/// <summary>«Видалити» a deal (DEAL-003 D4, R-07) at the version the card showed.</summary>
public sealed record DeleteDealCommand(Guid Id, int Version) : ICommand<Result>;
