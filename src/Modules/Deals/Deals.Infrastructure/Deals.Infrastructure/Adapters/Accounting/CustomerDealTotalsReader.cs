using Accounting.Contracts.Receivables;
using Deals.Application.Features.Deals.Queries.GetCustomerDealTotals;
using Mediator;

namespace Deals.Infrastructure.Adapters.Accounting;

/// <summary>
/// The port Accounting declares and Deals implements (ADR-0019, REC-001 R-07): the deal sums of «Взаєморозрахунки»,
/// matched to the client as «Угоди» does.
/// </summary>
internal sealed class CustomerDealTotalsReader(ISender sender) : ICustomerDealTotals
{
    public async Task<CustomerDealTotals> ReadAsync(Guid customerPublicId, DateOnly? from,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerDealTotalsQuery(customerPublicId, from), cancellationToken);
        if (!result.IsSuccess) throw new InvalidOperationException("Deal totals of the client could not be read.");
        var x = result.Value;
        return new CustomerDealTotals(x.Count, x.Amount, x.LeftOutCount, x.LeftOutAmount);
    }
}
