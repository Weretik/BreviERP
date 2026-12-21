using Counterparties.Domain.Customers.LegalEntities;

namespace Counterparties.Application.Features.Customers.Commands.SaveLegalEntity;

public sealed class SaveLegalEntityValidator : AbstractValidator<SaveLegalEntityCommand>
{
    public SaveLegalEntityValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty().WithMessage("Неправильний запит. Оновіть сторінку й спробуйте ще раз.");
        RuleFor(x => x.Actor.UserId).GreaterThan(0).WithMessage("Увійдіть знову.");
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.ExpectedRevision).GreaterThan(0).WithMessage("Оновіть сторінку й спробуйте ще раз.");
        RuleFor(x => x.Input).NotNull().WithMessage("Заповніть юрособу.");
        When(x => x.Input != null, () =>
        {
            RuleFor(x => x.Input.Name).NotEmpty().WithMessage("Введіть назву юрособи.")
                .MaximumLength(LegalEntityDetails.NameMaxLength).WithMessage("Назва — до 500 символів.");
            RuleFor(x => x.Input.TaxCode).MaximumLength(LegalEntityDetails.TaxCodeMaxLength).WithMessage("Код — до 80 символів.");
            RuleFor(x => x.Input.Iban).MaximumLength(60).WithMessage("IBAN — UA і 27 цифр.");
            RuleFor(x => x.Input.Address).MaximumLength(LegalEntityDetails.AddressMaxLength).WithMessage("Адреса — до 500 символів.");
        });
    }
}
