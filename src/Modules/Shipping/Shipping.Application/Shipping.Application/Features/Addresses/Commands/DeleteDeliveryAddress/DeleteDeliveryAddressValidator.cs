namespace Shipping.Application.Features.Addresses.Commands.DeleteDeliveryAddress;

public sealed class DeleteDeliveryAddressValidator : AbstractValidator<DeleteDeliveryAddressCommand>
{
    public DeleteDeliveryAddressValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома адреса.");
    }
}
