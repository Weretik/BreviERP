namespace Shipping.Application.Features.Addresses.Commands.SetDefaultDeliveryAddress;

public sealed class SetDefaultDeliveryAddressValidator : AbstractValidator<SetDefaultDeliveryAddressCommand>
{
    public SetDefaultDeliveryAddressValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома адреса.");
    }
}
