using Deals.Application.Features.Sales.Queries.GetMonthDeals;
using Deals.Contracts.Sales;
using Mediator;

namespace Deals.Infrastructure.Contracts.Sales;

internal sealed class DealSalesReader(ISender sender) : IDealSalesReader
{
    public async Task<IReadOnlyList<MonthDeal>> ReadMonthAsync(int year, int month, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetMonthDealsQuery(year, month), cancellationToken);
        return result.IsSuccess ? result.Value : throw new InvalidOperationException("Deals of the month could not be read.");
    }
}
