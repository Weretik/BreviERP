namespace Deals.Application.Features.Sales.Queries.GetMonthSales;

/// <summary>
/// «Продажі за місяць»: net sums (without the retro bonus) in UAH. Every total is counted from the same sales as
/// <paramref name="Deals"/> and the other months of the year.
/// </summary>
/// <param name="Month">The month asked for, <c>yyyy-MM</c>.</param>
/// <param name="WithoutPrepayment">Deals of the month left out only because no prepayment is marked.</param>
/// <param name="Managers">The managers with their figures of the month, by name; without sales too.</param>
/// <param name="Months">The twelve months of the year, January first.</param>
/// <param name="Deals">The sales of the month, newest first.</param>
public sealed record MonthSalesDto(
    string Month,
    decimal Total,
    int Count,
    int WithoutPrepayment,
    IReadOnlyList<SalesManagerDto> Managers,
    IReadOnlyList<SalesMonthDto> Months,
    IReadOnlyList<DealSaleDto> Deals);

/// <summary>A manager's sales of the month; <paramref name="UserId"/> is null for deals without a responsible employee.</summary>
public sealed record SalesManagerDto(int? UserId, string Name, decimal Total, int Count);

/// <summary>A bar of the chart: the month and each manager's part, only managers with sales in it.</summary>
public sealed record SalesMonthDto(string Month, decimal Total, int Count, IReadOnlyList<SalesPartDto> Parts);

public sealed record SalesPartDto(int? UserId, decimal Total, int Count);

/// <summary>One sale; <paramref name="Amount"/> is the net sum.</summary>
public sealed record DealSaleDto(
    Guid Id,
    DateOnly OpenedOn,
    string Title,
    Guid? CustomerId,
    string? CustomerName,
    int? ResponsibleUserId,
    string ResponsibleName,
    string? StageName,
    decimal Amount);
