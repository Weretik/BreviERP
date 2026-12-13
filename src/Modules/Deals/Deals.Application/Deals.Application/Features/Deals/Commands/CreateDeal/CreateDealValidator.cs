using Deals.Application.Features.Deals.Commands.Shared;

namespace Deals.Application.Features.Deals.Commands.CreateDeal;

public sealed class CreateDealValidator : AbstractValidator<CreateDealCommand>
{
    public CreateDealValidator()
    {
        RuleFor(x => x.Input).NotNull().SetValidator(new DealInputValidator());
        RuleFor(x => x.Input.CustomerId).NotNull().When(x => x.Input is not null).WithMessage("Оберіть клієнта.");
        RuleFor(x => x.RequestId).NotEqual(Guid.Empty).When(x => x.RequestId is not null)
            .WithMessage("Невідомий ідентифікатор запиту.");
    }
}
