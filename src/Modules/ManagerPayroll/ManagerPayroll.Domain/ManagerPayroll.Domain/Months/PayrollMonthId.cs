namespace ManagerPayroll.Domain.Months;

/// <summary>Identity of <see cref="PayrollMonth"/>; a version 7 GUID made by the code.</summary>
public readonly record struct PayrollMonthId(Guid Value)
{
    public static PayrollMonthId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
