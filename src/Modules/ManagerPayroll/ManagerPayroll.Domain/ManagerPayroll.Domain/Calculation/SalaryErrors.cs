namespace ManagerPayroll.Domain.Calculation;

/// <summary>What a salary is counted from: rules of the values (MPAY-001 R-03, R-04).</summary>
public static class SalaryErrors
{
    public static Error Period { get; } = Error.Validation("ManagerPayroll.Period.Invalid",
        "Місяць має бути у вигляді РРРР-ММ, наприклад 2026-12.", "month");

    public static Error Percent { get; } = Error.Validation("ManagerPayroll.Rates.Percent",
        "Відсоток має бути від 0 до 100.", "commissionPercent");

    public static Error FixedAmount { get; } = Error.Validation("ManagerPayroll.Rates.FixedAmount",
        $"Фіксована частина має бути від 0 до {SalaryRates.MaxFixedAmount:0} грн.", "fixedAmount");

    public static Error WorkDays { get; } = Error.Validation("ManagerPayroll.Days.WorkDays",
        "Робочих днів має бути від 1 до кількості днів у місяці.", "workDays");

    public static Error WorkedDays { get; } = Error.Validation("ManagerPayroll.Days.WorkedDays",
        "Відпрацьованих днів має бути від 0 до кількості робочих днів місяця.", "workedDays");
}
