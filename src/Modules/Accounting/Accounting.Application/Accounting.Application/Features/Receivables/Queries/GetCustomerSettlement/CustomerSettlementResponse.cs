using Accounting.Application.Features.Receivables.Shared;

namespace Accounting.Application.Features.Receivables.Queries.GetCustomerSettlement;

/// <summary>
/// «Взаєморозрахунки» in UAH kopecks (REC-001 R-02, R-03): <c>RemainderMinor</c> = opening balance (only while a start
/// date is set) + counted deals − paid; positive, the client owes Brevi; negative, an overpayment. The left-out deals
/// are the ones opened before the start date.
/// </summary>
public sealed record CustomerSettlementResponse(
    DateOnly? StartDate,
    CustomerOpeningBalanceResponse OpeningBalance,
    int DealCount,
    long DealsMinor,
    long PaidMinor,
    long RemainderMinor,
    int LeftOutDealCount,
    long LeftOutDealsMinor);
