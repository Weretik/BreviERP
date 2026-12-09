using Crm.Domain.Leads;

namespace Crm.Application.Features.Leads.Commands.CreateLead;

public sealed class CreateLeadValidator : AbstractValidator<CreateLeadCommand>
{
    public CreateLeadValidator()
    {
        RuleFor(x => x.Actor).NotNull();
        RuleFor(x => x.Input).NotNull();
        When(x => x.Input is not null, () =>
        {
            RuleFor(x => x.Input.RequestId).NotEqual(Guid.Empty).WithMessage("Некоректний ідентифікатор запиту.");
            RuleFor(x => x.Input.Company).NotEmpty().WithMessage("Вкажіть назву підприємства.")
                .MaximumLength(LeadLimits.ShortText).WithMessage($"Назва до {LeadLimits.ShortText} символів.");
            RuleFor(x => x.Input.Phone).NotEmpty().WithMessage("Вкажіть телефон.")
                .MaximumLength(LeadLimits.ShortText).WithMessage($"Телефон до {LeadLimits.ShortText} символів.");
            RuleFor(x => x.Input.Email).MaximumLength(LeadLimits.ShortText)
                .WithMessage($"Пошта до {LeadLimits.ShortText} символів.");
            RuleFor(x => x.Input.Region).MaximumLength(LeadLimits.ShortText)
                .WithMessage($"Регіон до {LeadLimits.ShortText} символів.");
            RuleFor(x => x.Input.Industry).MaximumLength(LeadLimits.ShortText)
                .WithMessage($"Галузь до {LeadLimits.ShortText} символів.");
            RuleFor(x => x.Input.WhomToCall).MaximumLength(LeadLimits.ShortText)
                .WithMessage($"«Кому дзвонити» до {LeadLimits.ShortText} символів.");
            RuleFor(x => x.Input.Comment).MaximumLength(LeadLimits.CommentMaxLength)
                .WithMessage($"Коментар до {LeadLimits.CommentMaxLength} символів.");
        });
    }
}
