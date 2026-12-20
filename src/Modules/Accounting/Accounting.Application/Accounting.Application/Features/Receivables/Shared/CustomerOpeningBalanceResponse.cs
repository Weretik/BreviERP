using Accounting.Domain.Receivables;

namespace Accounting.Application.Features.Receivables.Shared;

/// <summary>
/// «Початковий залишок» of a client in kopecks (REC-001 R-04): positive, the client owes Brevi; negative, Brevi owes
/// the client. <c>AmountMinor</c> 0 and <c>Version</c> 0 when none is entered.
/// </summary>
public sealed record CustomerOpeningBalanceResponse(Guid CustomerId, long AmountMinor, string? Comment,
    string? EnteredBy, DateTimeOffset? EnteredAt, int Version)
{
    public static CustomerOpeningBalanceResponse From(Guid customerId, CustomerOpeningBalance? balance) =>
        balance is null
            ? new(customerId, 0, null, null, null, 0)
            : new(customerId, balance.AmountMinor, balance.Comment, balance.EnteredBy, balance.EnteredAt,
                balance.Version);
}
