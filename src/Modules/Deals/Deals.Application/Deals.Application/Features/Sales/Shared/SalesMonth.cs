using System.Globalization;
using Deals.Application.Features.Deals.Shared;

namespace Deals.Application.Features.Sales.Shared;

/// <summary>A Kyiv calendar month of sales, written <c>yyyy-MM</c>; a deal belongs to the month it was opened in (DEAL-004 D2).</summary>
public readonly record struct SalesMonth(int Year, int Month)
{
    public const string Format = "yyyy-MM";
    public const string Message = "Місяць має бути у вигляді РРРР-ММ, наприклад 2026-12.";

    private DateOnly FirstDay => new(Year, Month, 1);

    /// <summary>The UTC instant the month starts in Kyiv.</summary>
    public DateTimeOffset Start => DealPeriod.StartOf(FirstDay);

    /// <summary>The UTC instant the next month starts.</summary>
    public DateTimeOffset End => DealPeriod.StartOf(FirstDay.AddMonths(1));

    public static SalesMonth Of(DateOnly day) => new(day.Year, day.Month);

    public static bool TryParse(string? value, out SalesMonth month)
    {
        var read = DateOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
                   && day.Year is >= 2000 and < 2100;
        month = read ? Of(day) : default;
        return read;
    }

    public override string ToString() => FirstDay.ToString(Format, CultureInfo.InvariantCulture);
}
