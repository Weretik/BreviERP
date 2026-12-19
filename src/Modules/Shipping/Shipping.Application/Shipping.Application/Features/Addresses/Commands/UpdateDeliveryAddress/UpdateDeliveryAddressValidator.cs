using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Commands.UpdateDeliveryAddress;

public sealed class UpdateDeliveryAddressValidator : AbstractValidator<UpdateDeliveryAddressCommand>
{
    public UpdateDeliveryAddressValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома адреса.");
        RuleFor(x => x.Input).NotNull().WithMessage("Заповніть адресу.").SetValidator(new AddressInputValidator());
    }
}
