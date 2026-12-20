namespace Accounting.Application.Features.Receivables.Queries.GetCustomerSettlement;

/// <summary>The formula of «Залишок» (REC-001 R-02), pure, in kopecks.</summary>
internal static class CustomerSettlementMath
{
    /// <summary>Hryvnias to kopecks, half away from zero, as the deal sums are shown.</summary>
    public static long Minor(decimal amount) =>
        (long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);

    /// <summary>The opening balance counts only while a start date is set.</summary>
    public static long Remainder(bool hasStartDate, long openingMinor, long dealsMinor, long paidMinor) =>
        (hasStartDate ? openingMinor : 0) + dealsMinor - paidMinor;
}
