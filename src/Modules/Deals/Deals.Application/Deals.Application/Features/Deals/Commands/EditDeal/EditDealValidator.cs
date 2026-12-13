using Deals.Application.Features.Deals.Commands.Shared;

namespace Deals.Application.Features.Deals.Commands.EditDeal;

public sealed class EditDealValidator : AbstractValidator<EditDealCommand>
{
    public EditDealValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома угода.");
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0).WithMessage("Невідома версія угоди. Оновіть сторінку.");
        RuleFor(x => x.Input).NotNull().SetValidator(new DealInputValidator());
    }
}
