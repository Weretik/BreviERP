using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;

namespace Crm.Application.Features.Leads.Commands.AssignLeadOwner;

/// <summary>«Менеджер» of a lead (R-14): a Manager takes a free lead or gives back his own; Admin gives any lead to anybody.</summary>
public sealed record AssignLeadOwnerCommand(LeadActor Actor, long Id, AssignLeadOwnerInput Input)
    : ICommand<Result<LeadDetailResponse>>;

public sealed class AssignLeadOwnerValidator : AbstractValidator<AssignLeadOwnerCommand>
{
    public AssignLeadOwnerValidator()
    {
        RuleFor(x => x.Actor).NotNull();
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Input).NotNull();
        When(x => x.Input is not null, () =>
        {
            RuleFor(x => x.Input.Version).GreaterThan(0);
            RuleFor(x => x.Input.OwnerUserId).GreaterThan(0).When(x => x.Input.OwnerUserId is not null)
                .WithMessage("Оберіть менеджера.");
        });
    }
}
