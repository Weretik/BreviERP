namespace Counterparties.Application.Features.Customers.Commands.RemoveCustomerAlias;

public sealed class RemoveCustomerAliasValidator : AbstractValidator<RemoveCustomerAliasCommand>
{
    public RemoveCustomerAliasValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty().WithMessage("Неправильний запит. Оновіть сторінку й спробуйте ще раз.");
        RuleFor(x => x.Actor.UserId).GreaterThan(0).WithMessage("Увійдіть знову.");
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.ExpectedRevision).GreaterThan(0).WithMessage("Оновіть сторінку й спробуйте ще раз.");
        RuleFor(x => x.AliasId).NotEmpty().WithMessage("Оберіть назву.");
    }
}
