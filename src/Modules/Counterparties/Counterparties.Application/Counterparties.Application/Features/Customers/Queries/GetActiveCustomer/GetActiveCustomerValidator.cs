namespace Counterparties.Application.Features.Customers.Queries.GetActiveCustomer;

public sealed class GetActiveCustomerValidator : AbstractValidator<GetActiveCustomerQuery>
{
    public GetActiveCustomerValidator()
    {
        RuleFor(x => x.PublicId).NotEqual(Guid.Empty).WithMessage("Оберіть клієнта.");
    }
}
