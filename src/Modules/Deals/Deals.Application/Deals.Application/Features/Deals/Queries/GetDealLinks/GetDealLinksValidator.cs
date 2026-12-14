namespace Deals.Application.Features.Deals.Queries.GetDealLinks;

public sealed class GetDealLinksValidator : AbstractValidator<GetDealLinksQuery>
{
    public GetDealLinksValidator() => RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома угода.");
}
