namespace Deals.Application.Features.Deals.Queries.GetCustomerDealTotals;

public sealed class GetCustomerDealTotalsValidator : AbstractValidator<GetCustomerDealTotalsQuery>
{
    public GetCustomerDealTotalsValidator() =>
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
}
