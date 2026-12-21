using Accounting.Application.Abstractions;
using Accounting.Application.Features.Receivables.Shared;
using Accounting.Contracts.Receivables;
using Accounting.Domain.Categories;
using Accounting.Domain.Counterparties;
using Accounting.Domain.Movements;

namespace Accounting.Application.Features.Receivables.Queries.GetCustomerSettlement;

/// <summary>
/// Projections only (REC-001 R-07): the policy, the client's opening balance, its active UAH operations of both ledgers
/// (those of the clients merged into it too, CP-004 R-06) summed in SQL from the start date, and the deal sums through <see cref="ICustomerDealTotals"/>.
/// </summary>
public sealed class GetCustomerSettlementHandler(IAccountingDbContext db, ICustomerDealTotals deals,
    IAccountingCustomerReader customers)
    : IQueryHandler<GetCustomerSettlementQuery, Result<CustomerSettlementResponse>>
{
    private const string Uah = "UAH";

    public async ValueTask<Result<CustomerSettlementResponse>> Handle(GetCustomerSettlementQuery query,
        CancellationToken cancellationToken)
    {
        var start = (await ReceivablesReads.PolicyAsync(db, cancellationToken))?.StartDate;
        var opening = CustomerOpeningBalanceResponse.From(query.CustomerId,
            await ReceivablesReads.OpeningAsync(db, query.CustomerId, cancellationToken));
        var paid = await PaidMinorAsync(query.CustomerId, start, cancellationToken);
        var totals = await deals.ReadAsync(query.CustomerId, start, cancellationToken);

        var dealsMinor = CustomerSettlementMath.Minor(totals.Amount);
        return new CustomerSettlementResponse(start, opening, totals.Count, dealsMinor, paid,
            CustomerSettlementMath.Remainder(start is not null, opening.AmountMinor, dealsMinor, paid),
            totals.LeftOutCount, CustomerSettlementMath.Minor(totals.LeftOutAmount));
    }

    /// <summary>Money received from the client minus money returned to it, from the start date on.</summary>
    private async Task<long> PaidMinorAsync(Guid customerId, DateOnly? start, CancellationToken cancellationToken)
    {
        var ids = (await customers.FindCardIdsAsync(customerId, cancellationToken)).Select(x => (string?)x.ToString("D")).ToList();
        var rows = db.Transactions.AsNoTracking().Where(x => x.Status == MovementStatus.Active
            && x.CounterpartyKind == CounterpartyKind.Client && ids.Contains(x.CounterpartyId) && x.Currency == Uah);
        if (start is { } from) rows = rows.Where(x => x.Date >= from);
        var sums = await rows.GroupBy(x => x.Type).Select(g => new { Type = g.Key, Sum = g.Sum(x => x.AmountMinor) })
            .ToListAsync(cancellationToken);
        return sums.Sum(x => x.Type == CategoryDirection.Income ? x.Sum : -x.Sum);
    }
}
