namespace Deals.Application.Features.Deals.Queries.GetDeals;

public sealed record DealsPageDto(IReadOnlyList<DealSummaryDto> Items, int Page, int PageSize, int Total);
