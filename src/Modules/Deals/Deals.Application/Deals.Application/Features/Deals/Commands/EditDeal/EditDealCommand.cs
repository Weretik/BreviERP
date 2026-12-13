using Deals.Application.Features.Deals.Commands.Shared;
using Deals.Application.Features.Deals.Queries.GetDeal;

namespace Deals.Application.Features.Deals.Commands.EditDeal;

/// <summary>«Редагувати» a deal (DEAL-002 R-03): the fields and lines as a whole, at the version the form was opened at.</summary>
public sealed record EditDealCommand(Guid Id, int Version, DealInput Input) : ICommand<Result<DealDetailDto>>;
