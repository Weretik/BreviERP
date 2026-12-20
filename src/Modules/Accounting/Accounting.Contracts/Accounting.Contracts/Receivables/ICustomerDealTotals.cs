namespace Accounting.Contracts.Receivables;

/// <summary>
/// Deal sums of a client for «Взаєморозрахунки» (REC-001 R-02, R-03): declared here, implemented by the Deals module, so
/// Accounting never references Deals (ADR-0019). The client is matched as «Угоди» does (merged clients and KeepinCRM
/// names); only deals in UAH count, and a failed deal never does.
/// </summary>
public interface ICustomerDealTotals
{
    /// <param name="from">The start date (Kyiv day, included); null counts every deal.</param>
    Task<CustomerDealTotals> ReadAsync(Guid customerPublicId, DateOnly? from, CancellationToken cancellationToken);
}

/// <summary>Counted deals (opened on <c>from</c> or later) and left-out ones (before it), how many and their sum in UAH.</summary>
public sealed record CustomerDealTotals(int Count, decimal Amount, int LeftOutCount, decimal LeftOutAmount);
