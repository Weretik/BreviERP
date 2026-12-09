namespace Catalog.Application.Features.Product.Commands.RemoveSewingPassport;

public sealed class RemoveSewingPassportValidator : AbstractValidator<RemoveSewingPassportCommand>
{
    public RemoveSewingPassportValidator() => RuleFor(x => x.ProductId).GreaterThan(0).WithMessage("Вкажіть модель.");
}
