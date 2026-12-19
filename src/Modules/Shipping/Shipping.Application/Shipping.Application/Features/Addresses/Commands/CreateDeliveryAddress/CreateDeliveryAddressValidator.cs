using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Commands.CreateDeliveryAddress;

public sealed class CreateDeliveryAddressValidator : AbstractValidator<CreateDeliveryAddressCommand>
{
    public CreateDeliveryAddressValidator()
    {
        RuleFor(x => x.CustomerId).NotEqual(Guid.Empty).WithMessage("Невідомий клієнт.");
        RuleFor(x => x.Input).NotNull().WithMessage("Заповніть адресу.").SetValidator(new AddressInputValidator());
        RuleFor(x => x.RequestId).NotEqual(Guid.Empty).When(x => x.RequestId is not null)
            .WithMessage("Невірний ідентифікатор запиту.");
    }
}
