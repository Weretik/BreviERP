using Production.Application.Features.Orders.Shared.Validation;
using Production.Application.Features.Payroll.Shared;
using Production.Application.Features.Timesheet.Shared;

namespace Production.Application.Features.Timesheet.Queries.GetTimesheetMonth;

public sealed class GetTimesheetMonthValidator : AbstractValidator<GetTimesheetMonthQuery>
{
    public GetTimesheetMonthValidator()
    {
        RuleFor(x => x.Actor).ValidActor();
        RuleFor(x => x.Month).Must(x => PayrollMonths.TryParse(x, out _)).WithMessage(TimesheetMessages.Month);
    }
}
