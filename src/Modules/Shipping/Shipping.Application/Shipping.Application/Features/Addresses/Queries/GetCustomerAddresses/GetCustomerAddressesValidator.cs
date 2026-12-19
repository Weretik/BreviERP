namespace Shipping.Application.Features.Addresses.Queries.GetCustomerAddresses;

public sealed class GetCustomerAddressesValidator : AbstractValidator<GetCustomerAddressesQuery>
{
    public GetCustomerAddressesValidator()
    {
        RuleFor(x => x.CustomerId).NotEqual(Guid.Empty).WithMessage("Невідомий клієнт.");
    }
}
