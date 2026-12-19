using Shipping.Application.Features.Shipments.Shared;

namespace Shipping.Application.Features.Shipments.Commands.CreateShipment;

public sealed class CreateShipmentValidator : AbstractValidator<CreateShipmentCommand>
{
    public CreateShipmentValidator()
    {
        RuleFor(x => x.CustomerId).NotEqual(Guid.Empty).WithMessage("Невідомий клієнт.");
        RuleFor(x => x.Input).NotNull().WithMessage("Заповніть відправку.").SetValidator(new ShipmentInputValidator());
        RuleFor(x => x.RequestId).NotEqual(Guid.Empty).When(x => x.RequestId is not null)
            .WithMessage("Невірний ідентифікатор запиту.");
    }
}
