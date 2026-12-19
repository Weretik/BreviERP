namespace Deals.Application.Features.Deals.Queries.GetDeals;

/// <param name="Totals">Every deal of the filter, not only the page, by currency: how many and their sum (the client card
/// «Фінанси» compares it with the payments).</param>
public sealed record DealsPageDto(IReadOnlyList<DealSummaryDto> Items, int Page, int PageSize, int Total,
    IReadOnlyList<DealCurrencyTotal> Totals);

/// <param name="Amount">The sum of the deals in full, retro bonus included.</param>
public sealed record DealCurrencyTotal(string Currency, int Count, decimal Amount);
