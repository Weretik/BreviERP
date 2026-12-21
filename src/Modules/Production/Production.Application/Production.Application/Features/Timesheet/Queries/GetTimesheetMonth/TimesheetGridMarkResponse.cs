namespace Production.Application.Features.Timesheet.Queries.GetTimesheetMonth;

/// <summary>A marked date; <c>Version</c> is sent back when the mark is corrected.</summary>
public sealed record TimesheetGridMarkResponse(DateOnly Date, int Minutes, int Version);
