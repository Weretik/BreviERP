namespace Deals.Application.Features.Deals.Queries.GetDeals;

/// <summary>A page of «Угоди», newest opened first (DEAL-001 R-07).</summary>
/// <param name="Search">Words of the deal title or client name; every word must match.</param>
/// <param name="Stage">The stage exactly as KeepinCRM names it; null for every stage.</param>
/// <param name="CustomerId">Public id of a client of «Клієнти»; null for every client.</param>
/// <param name="ResponsibleUserId">Id of the responsible Brevi employee; null for every employee.</param>
/// <param name="OpenedFrom">First Kyiv day a deal was opened, included; null for no lower bound.</param>
/// <param name="OpenedTo">Last Kyiv day a deal was opened, included; null for no upper bound.</param>
public sealed record GetDealsQuery(
    int Page = 1,
    int PageSize = GetDealsQuery.DefaultPageSize,
    string? Search = null,
    string? Stage = null,
    Guid? CustomerId = null,
    int? ResponsibleUserId = null,
    DateOnly? OpenedFrom = null,
    DateOnly? OpenedTo = null) : IQuery<Result<DealsPageDto>>
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 100;
}
