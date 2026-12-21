using Counterparties.Domain.Customers.Aliases;

namespace Counterparties.Application.Features.Customers.Commands.SaveCustomerAlias;

public sealed class SaveCustomerAliasValidator : AbstractValidator<SaveCustomerAliasCommand>
{
    public SaveCustomerAliasValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty().WithMessage("Неправильний запит. Оновіть сторінку й спробуйте ще раз.");
        RuleFor(x => x.Actor.UserId).GreaterThan(0).WithMessage("Увійдіть знову.");
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.ExpectedRevision).GreaterThan(0).WithMessage("Оновіть сторінку й спробуйте ще раз.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("Введіть назву.")
            .MaximumLength(CustomerAlias.NameMaxLength).WithMessage("Назва — до 300 символів.");
    }
}
