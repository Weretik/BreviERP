namespace ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;

public sealed class GetPayrollMonthValidator : AbstractValidator<GetPayrollMonthQuery>
{
    public GetPayrollMonthValidator() =>
        RuleFor(x => x.Month).Must(x => PayrollPeriod.Create(x).IsSuccess).WithMessage(SalaryErrors.Period.Message);
}
