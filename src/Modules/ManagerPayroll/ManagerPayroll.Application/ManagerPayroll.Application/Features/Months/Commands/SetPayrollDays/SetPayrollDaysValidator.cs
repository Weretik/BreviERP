namespace ManagerPayroll.Application.Features.Months.Commands.SetPayrollDays;

public sealed class SetPayrollDaysValidator : AbstractValidator<SetPayrollDaysCommand>
{
    public const int MaxManagers = 100;

    public SetPayrollDaysValidator()
    {
        RuleFor(x => x.Month).Must(x => PayrollPeriod.Create(x).IsSuccess).WithMessage(SalaryErrors.Period.Message);
        RuleFor(x => x.WorkDays).InclusiveBetween(1, 31).WithMessage(SalaryErrors.WorkDays.Message);
        RuleFor(x => x.Managers).NotNull().WithMessage("Список менеджерів обов'язковий, хоча б порожній.")
            .Must(x => x is null || x.Count <= MaxManagers).WithMessage($"Менеджерів може бути до {MaxManagers}.")
            .Must(x => x is null || x.Select(m => m.UserId).Distinct().Count() == x.Count)
            .WithMessage("Менеджер вказаний двічі.");
        RuleForEach(x => x.Managers).ChildRules(manager =>
        {
            manager.RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Невідомий менеджер.");
            manager.RuleFor(x => x.WorkedDays).InclusiveBetween(0, 31).When(x => x.WorkedDays is not null)
                .WithMessage(SalaryErrors.WorkedDays.Message);
        });
    }
}
