using Accounting.Domain.Receivables;

namespace Accounting.Application.Features.Receivables.Commands.SetCustomerOpeningBalance;

public sealed class SetCustomerOpeningBalanceValidator : AbstractValidator<SetCustomerOpeningBalanceCommand>
{
    public SetCustomerOpeningBalanceValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.Comment).MaximumLength(CustomerOpeningBalance.CommentMaxLength)
            .WithMessage($"Коментар — не довше {CustomerOpeningBalance.CommentMaxLength} символів.");
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0).WithMessage("Оновіть сторінку і спробуйте ще раз.");
        RuleFor(x => x.By).NotEmpty().MaximumLength(CustomerOpeningBalance.ByMaxLength);
    }
}
