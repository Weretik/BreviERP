namespace Production.Application.Features.Timesheet.Queries.GetTimesheetMonth;

/// <summary>A worker of the month; <c>Days</c> counts the dates with hours above 0.</summary>
public sealed record TimesheetGridRowResponse(int EmployeeId, string Name, string Position, bool IsActive, int Days,
    int Minutes, IReadOnlyList<TimesheetGridMarkResponse> Marks);
