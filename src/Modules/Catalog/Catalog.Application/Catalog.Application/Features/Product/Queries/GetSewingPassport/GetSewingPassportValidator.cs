namespace Catalog.Application.Features.Product.Queries.GetSewingPassport;

public sealed class GetSewingPassportValidator : AbstractValidator<GetSewingPassportQuery>
{
    public GetSewingPassportValidator() => RuleFor(x => x.ProductId).GreaterThan(0).WithMessage("Вкажіть модель.");
}
