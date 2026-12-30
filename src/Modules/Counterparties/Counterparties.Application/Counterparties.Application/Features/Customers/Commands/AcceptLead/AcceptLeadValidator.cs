namespace Counterparties.Application.Features.Customers.Commands.AcceptLead;

public sealed class AcceptLeadValidator : AbstractValidator<AcceptLeadCommand>
{
    public AcceptLeadValidator()
    {
        RuleFor(x => x.CustomerId).NotEqual(Guid.Empty).WithMessage("Оберіть клієнта.");
        RuleFor(x => x.Lead).NotNull();
        When(x => x.Lead is not null, () =>
        {
            RuleFor(x => x.Lead.LeadId).GreaterThan(0);
            RuleFor(x => x.Lead.RequestId).NotEmpty().WithMessage("Некоректний ідентифікатор запиту.");
            RuleFor(x => x.Lead.ActorUserId).GreaterThan(0);
            RuleFor(x => x.Lead.ResponsibleUserId).GreaterThan(0).WithMessage("Оберіть відповідального менеджера зі списку.");
            RuleFor(x => x.Lead.Company).NotEmpty().WithMessage("Вкажіть назву підприємства.")
                .MaximumLength(300).WithMessage("Назва до 300 символів.");
            RuleFor(x => x.Lead.TaxCode).MaximumLength(80).WithMessage("ЄДРПОУ / ІПН до 80 символів.");
            RuleFor(x => x.Lead.ContactName).MaximumLength(300).WithMessage("Ім'я контакту до 300 символів.");
            RuleFor(x => x.Lead.Phones).NotNull();
            RuleFor(x => x.Lead.Emails).NotNull();
        });
    }
}
