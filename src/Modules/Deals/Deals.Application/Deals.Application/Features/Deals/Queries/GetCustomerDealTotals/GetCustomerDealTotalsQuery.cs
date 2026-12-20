namespace Deals.Application.Features.Deals.Queries.GetCustomerDealTotals;

/// <summary>
/// Deal sums of a client card for «Взаєморозрахунки» (REC-001 R-02, R-03): <c>From</c> is the start date (Kyiv day,
/// included), null to count every deal.
/// </summary>
public sealed record GetCustomerDealTotalsQuery(Guid CustomerId, DateOnly? From) : IQuery<Result<CustomerDealTotalsDto>>;
