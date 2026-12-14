using Deals.Contracts.Links;

namespace Deals.Application.Features.Deals.Queries.GetDealLinks;

/// <summary>Records of other modules linked to a deal, for the warning before «Видалити» (DEAL-003 R-08).</summary>
public sealed record GetDealLinksQuery(Guid Id) : IQuery<Result<IReadOnlyList<DealLinkCount>>>;
