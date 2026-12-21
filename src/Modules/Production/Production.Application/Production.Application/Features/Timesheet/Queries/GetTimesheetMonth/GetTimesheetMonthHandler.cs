using Production.Application.Abstractions;
using Production.Application.Features.Payroll.Shared;
using Production.Application.Features.Timesheet.Shared;
using Production.Application.Features.Work.Shared;

namespace Production.Application.Features.Timesheet.Queries.GetTimesheetMonth;

public sealed class GetTimesheetMonthHandler(IProductionDbContext db, TimeProvider clock)
    : IQueryHandler<GetTimesheetMonthQuery, Result<TimesheetGridResponse>>
{
    public async ValueTask<Result<TimesheetGridResponse>> Handle(GetTimesheetMonthQuery query,
        CancellationToken cancellationToken)
    {
        if (!query.Actor.CanKeepTime) return Result<TimesheetGridResponse>.Forbidden(TimesheetMessages.CannotSee);
        if (!PayrollMonths.TryParse(query.Month, out var month))
            return Result<TimesheetGridResponse>.Invalid(new ValidationError("Month", TimesheetMessages.Month));
        var next = month.AddMonths(1);
        var employees = await db.Employees.AsNoTracking().ToListAsync(cancellationToken);
        var marks = (await db.TimeEntries.AsNoTracking().Where(x => x.WorkDate >= month && x.WorkDate < next)
            .OrderBy(x => x.WorkDate).ToListAsync(cancellationToken)).ToLookup(x => x.EmployeeId);
        var closed = await PayrollMonths.IsClosedAsync(db, month, cancellationToken);

        var rows = employees.Where(x => x.IsActive || marks.Contains(x.Id))
            .OrderByDescending(x => x.IsActive).ThenBy(x => x.FullName, StringComparer.CurrentCultureIgnoreCase)
            .Select(x => new TimesheetGridRowResponse(x.Id.Value, x.FullName, x.Position, x.IsActive,
                marks[x.Id].Count(e => e.Minutes > 0), marks[x.Id].Sum(e => e.Minutes),
                [.. marks[x.Id].Select(e => new TimesheetGridMarkResponse(e.WorkDate, e.Minutes, e.Version))]))
            .ToList();

        return Result.Success(new TimesheetGridResponse(PayrollMonths.Format(month), WorkshopDay.Today(clock), closed,
            rows));
    }
}
