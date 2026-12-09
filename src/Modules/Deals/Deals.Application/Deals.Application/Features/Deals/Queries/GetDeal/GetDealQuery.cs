namespace Deals.Application.Features.Deals.Queries.GetDeal;

/// <summary>One deal of «Угоди» with its lines (DEAL-001 R-08).</summary>
public sealed record GetDealQuery(Guid Id) : IQuery<Result<DealDetailDto>>;
