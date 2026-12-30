namespace ManagerPayroll.Domain.Months.Payouts;

/// <summary>Identity of <see cref="SalaryPayout"/>; a version 7 GUID made by the code.</summary>
public readonly record struct SalaryPayoutId(Guid Value)
{
    public static SalaryPayoutId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
