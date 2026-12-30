namespace Crm.Application.Features.Leads.Commands.ConvertLead;

public sealed class ConvertLeadValidator : AbstractValidator<ConvertLeadCommand>
{
    public ConvertLeadValidator()
    {
        RuleFor(x => x.Actor).NotNull();
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Input).NotNull();
        When(x => x.Input is not null, () =>
        {
            RuleFor(x => x.Input.RequestId).NotEmpty().WithMessage("Некоректний ідентифікатор запиту.");
            RuleFor(x => x.Input.Version).GreaterThan(0);
            RuleFor(x => x.Input.CustomerPublicId).NotEqual(Guid.Empty).WithMessage("Оберіть клієнта.");
            RuleFor(x => x.Input.TaxCode).MaximumLength(80).WithMessage("ЄДРПОУ / ІПН до 80 символів.");
            RuleFor(x => x.Input.ResponsibleUserId).GreaterThan(0).When(x => x.Input.ResponsibleUserId is not null)
                .WithMessage("Оберіть відповідального менеджера.");
        });
    }
}
