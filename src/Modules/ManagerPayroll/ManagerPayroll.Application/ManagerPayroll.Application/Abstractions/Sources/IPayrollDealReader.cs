namespace ManagerPayroll.Application.Abstractions.Sources;

/// <summary>Deals of a month through the contract of Deals, which owns the rule of what counts (DEAL-004).</summary>
public interface IPayrollDealReader
{
    /// <summary>Every deal opened in the month, oldest first, counted or not.</summary>
    Task<IReadOnlyList<PayrollDeal>> ReadAsync(PayrollPeriod period, CancellationToken cancellationToken);
}

/// <summary>A deal of the month; <paramref name="LeftOut"/> is why it is not a sale, null when it is.</summary>
public sealed record PayrollDeal(
    DealId Id,
    string Title,
    string? CustomerName,
    UserId? ResponsibleUserId,
    string? ResponsibleName,
    DateOnly OpenedOn,
    DateOnly? PrepaidOn,
    decimal Total,
    decimal RetroBonus,
    LeftOutReason? LeftOut);
