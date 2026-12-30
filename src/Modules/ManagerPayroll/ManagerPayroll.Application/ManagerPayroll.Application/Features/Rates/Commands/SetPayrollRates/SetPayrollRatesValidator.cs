namespace ManagerPayroll.Application.Features.Rates.Commands.SetPayrollRates;

public sealed class SetPayrollRatesValidator : AbstractValidator<SetPayrollRatesCommand>
{
    public SetPayrollRatesValidator()
    {
        RuleFor(x => x.FromMonth).Must(x => PayrollPeriod.Create(x).IsSuccess).WithMessage(SalaryErrors.Period.Message);
        RuleFor(x => x.CommissionPercent).InclusiveBetween(0m, 100m).WithMessage(SalaryErrors.Percent.Message);
        RuleFor(x => x.FixedAmount).InclusiveBetween(0m, SalaryRates.MaxFixedAmount)
            .WithMessage(SalaryErrors.FixedAmount.Message);
    }
}
