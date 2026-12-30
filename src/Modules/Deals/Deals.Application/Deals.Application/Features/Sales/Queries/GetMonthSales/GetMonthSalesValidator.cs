using Deals.Application.Features.Sales.Shared;

namespace Deals.Application.Features.Sales.Queries.GetMonthSales;

public sealed class GetMonthSalesValidator : AbstractValidator<GetMonthSalesQuery>
{
    public GetMonthSalesValidator() =>
        RuleFor(x => x.Month).Must(x => SalesMonth.TryParse(x, out _)).WithMessage(SalesMonth.Message);
}
