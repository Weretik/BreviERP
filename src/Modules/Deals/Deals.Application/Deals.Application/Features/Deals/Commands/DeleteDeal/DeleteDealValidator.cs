namespace Deals.Application.Features.Deals.Commands.DeleteDeal;

public sealed class DeleteDealValidator : AbstractValidator<DeleteDealCommand>
{
    public DeleteDealValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома угода.");
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0).WithMessage("Невідома версія угоди. Оновіть сторінку.");
    }
}
