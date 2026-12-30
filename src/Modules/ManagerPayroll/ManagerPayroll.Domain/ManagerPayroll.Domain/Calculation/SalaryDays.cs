namespace ManagerPayroll.Domain.Calculation;

/// <summary>Working days of the month and how many of them a manager worked (MPAY-001 R-03); all when not said.</summary>
public readonly record struct SalaryDays
{
    private SalaryDays(int workDays, int workedDays)
    {
        WorkDays = workDays;
        WorkedDays = workedDays;
    }

    public int WorkDays { get; }
    public int WorkedDays { get; }

    public static DomainResult<SalaryDays> Create(int workDays, int? workedDays)
    {
        if (workDays is < 1 or > 31) return SalaryErrors.WorkDays;
        var worked = workedDays ?? workDays;
        return worked < 0 || worked > workDays ? SalaryErrors.WorkedDays : new SalaryDays(workDays, worked);
    }
}
