using System.Globalization;

namespace ManagerPayroll.Domain.Calculation;

/// <summary>The calendar month of a salary, written <c>yyyy-MM</c> and stored as its first day.</summary>
public readonly record struct PayrollPeriod
{
    public const string Format = "yyyy-MM";
    private static readonly DateOnly Earliest = new(2000, 1, 1);
    private static readonly DateOnly Latest = new(2099, 12, 1);

    private PayrollPeriod(DateOnly firstDay) => FirstDay = firstDay;

    public DateOnly FirstDay { get; }
    public int Year => FirstDay.Year;
    public int Month => FirstDay.Month;
    public int Days => DateTime.DaysInMonth(Year, Month);

    /// <summary>Monday to Friday, holidays not known (MPAY-001 R-03); the director corrects them.</summary>
    public int DefaultWorkDays
    {
        get
        {
            var first = FirstDay;
            return Enumerable.Range(0, Days)
                .Count(x => first.AddDays(x).DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday));
        }
    }

    /// <summary>The month a day falls in.</summary>
    public static PayrollPeriod Of(DateOnly day) => new(new DateOnly(day.Year, day.Month, 1));

    public static DomainResult<PayrollPeriod> Create(string? value) =>
        DateOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
        && day >= Earliest && day <= Latest
            ? Of(day)
            : SalaryErrors.Period;

    public override string ToString() => FirstDay.ToString(Format, CultureInfo.InvariantCulture);
}
