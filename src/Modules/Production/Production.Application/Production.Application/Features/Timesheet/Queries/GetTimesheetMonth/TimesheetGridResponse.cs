namespace Production.Application.Features.Timesheet.Queries.GetTimesheetMonth;

/// <summary>The grid of a month; <c>Today</c> is the workshop day, later dates cannot be marked.</summary>
public sealed record TimesheetGridResponse(string Month, DateOnly Today, bool IsMonthClosed,
    IReadOnlyList<TimesheetGridRowResponse> Rows);
