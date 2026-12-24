namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByNames;

public sealed class GetCustomersByNamesValidator : AbstractValidator<GetCustomersByNamesQuery>
{
    public GetCustomersByNamesValidator()
    {
        RuleFor(x => x.Names).NotNull().Must(x => x.Count <= 5000).WithMessage("Забагато назв за один запит.");
    }
}
