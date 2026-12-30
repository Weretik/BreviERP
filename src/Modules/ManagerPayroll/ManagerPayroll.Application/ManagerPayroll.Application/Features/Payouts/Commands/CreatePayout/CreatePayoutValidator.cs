namespace ManagerPayroll.Application.Features.Payouts.Commands.CreatePayout;

public sealed class CreatePayoutValidator : AbstractValidator<CreatePayoutCommand>
{
    public CreatePayoutValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty().WithMessage("Невідомий ідентифікатор запиту.");
        RuleFor(x => x.Month).Must(x => PayrollPeriod.Create(x).IsSuccess).WithMessage(SalaryErrors.Period.Message);
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Невідомий менеджер.");
        RuleFor(x => x.AccountId).NotEmpty().WithMessage("Оберіть рахунок.");
        RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Оберіть категорію.");
        RuleFor(x => x.PaidOn).NotEmpty().WithMessage("Вкажіть дату виплати.");
        RuleFor(x => x.ExpectedAmount).GreaterThan(0).WithMessage(PayrollMonthErrors.NothingToPay.Message);
        RuleFor(x => x.By).NotEmpty().WithMessage("Не вдалося визначити, хто робить виплату.");
    }
}
