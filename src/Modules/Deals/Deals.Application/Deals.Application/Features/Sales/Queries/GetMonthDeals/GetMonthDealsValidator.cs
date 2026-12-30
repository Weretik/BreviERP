using Deals.Application.Features.Sales.Shared;

namespace Deals.Application.Features.Sales.Queries.GetMonthDeals;

public sealed class GetMonthDealsValidator : AbstractValidator<GetMonthDealsQuery>
{
    public GetMonthDealsValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2099).WithMessage(SalesMonth.Message);
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage(SalesMonth.Message);
    }
}
