namespace ManagerPayroll.Application.Features.Payouts.Commands.CancelPayout;

public sealed class CancelPayoutValidator : AbstractValidator<CancelPayoutCommand>
{
    public CancelPayoutValidator()
    {
        RuleFor(x => x.PayoutId).NotEmpty().WithMessage("Невідома виплата.");
        RuleFor(x => x.By).NotEmpty().WithMessage("Не вдалося визначити, хто скасовує виплату.");
    }
}
