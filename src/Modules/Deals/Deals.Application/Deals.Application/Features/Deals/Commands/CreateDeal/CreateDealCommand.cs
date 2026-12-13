using Deals.Application.Features.Deals.Commands.Shared;
using Deals.Application.Features.Deals.Queries.GetDeal;

namespace Deals.Application.Features.Deals.Commands.CreateDeal;

/// <summary>«Нова угода» on «Угоди» or the client card (DEAL-002 R-01, R-02).</summary>
public sealed record CreateDealCommand(DealInput Input, Guid? RequestId = null) : ICommand<Result<DealDetailDto>>;
