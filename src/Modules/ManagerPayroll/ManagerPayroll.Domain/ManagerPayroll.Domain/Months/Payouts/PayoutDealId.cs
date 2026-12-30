namespace ManagerPayroll.Domain.Months.Payouts;

/// <summary>Identity of <see cref="PayoutDeal"/>; a version 7 GUID made by the code.</summary>
public readonly record struct PayoutDealId(Guid Value)
{
    public static PayoutDealId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
