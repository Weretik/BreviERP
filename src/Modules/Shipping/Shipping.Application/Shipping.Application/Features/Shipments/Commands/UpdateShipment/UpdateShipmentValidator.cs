using Shipping.Application.Features.Shipments.Shared;

namespace Shipping.Application.Features.Shipments.Commands.UpdateShipment;

public sealed class UpdateShipmentValidator : AbstractValidator<UpdateShipmentCommand>
{
    public UpdateShipmentValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома відправка.");
        RuleFor(x => x.Input).NotNull().WithMessage("Заповніть відправку.").SetValidator(new ShipmentInputValidator());
    }
}
