namespace ManagerPayroll.Domain.Rates;

/// <summary>Identity of <see cref="PayrollRate"/>; a version 7 GUID made by the code.</summary>
public readonly record struct PayrollRateId(Guid Value)
{
    public static PayrollRateId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
