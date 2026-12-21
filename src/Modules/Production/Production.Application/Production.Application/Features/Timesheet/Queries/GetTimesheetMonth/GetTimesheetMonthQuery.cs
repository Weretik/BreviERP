using Production.Application.Features.Orders.Shared.Access;

namespace Production.Application.Features.Timesheet.Queries.GetTimesheetMonth;

/// <summary>«Табель робочого часу» of a month (PRD-D80): workers in rows, the marks of each date.</summary>
public sealed record GetTimesheetMonthQuery(ProductionActor Actor, string Month)
    : IQuery<Result<TimesheetGridResponse>>;
