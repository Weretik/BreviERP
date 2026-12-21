namespace Counterparties.Application.Features.Customers.Queries.GetCustomerNames;

public sealed class GetCustomerNamesValidator : AbstractValidator<GetCustomerNamesQuery>
{
    public GetCustomerNamesValidator() => RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
}
