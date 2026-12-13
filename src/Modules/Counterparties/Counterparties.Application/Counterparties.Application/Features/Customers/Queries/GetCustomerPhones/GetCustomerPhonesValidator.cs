namespace Counterparties.Application.Features.Customers.Queries.GetCustomerPhones;

public sealed class GetCustomerPhonesValidator : AbstractValidator<GetCustomerPhonesQuery>
{
    public GetCustomerPhonesValidator()
    {
        RuleFor(x => x.PublicId).NotEqual(Guid.Empty).WithMessage("Оберіть клієнта.");
    }
}
