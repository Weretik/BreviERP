namespace Deals.Application.Features.Deals.Queries.GetDeal;

public sealed class GetDealValidator : AbstractValidator<GetDealQuery>
{
    public GetDealValidator() =>
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома угода.");
}
