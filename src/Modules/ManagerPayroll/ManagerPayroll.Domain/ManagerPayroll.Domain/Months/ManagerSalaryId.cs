namespace ManagerPayroll.Domain.Months;

/// <summary>Identity of <see cref="ManagerSalary"/>; a version 7 GUID made by the code.</summary>
public readonly record struct ManagerSalaryId(Guid Value)
{
    public static ManagerSalaryId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
