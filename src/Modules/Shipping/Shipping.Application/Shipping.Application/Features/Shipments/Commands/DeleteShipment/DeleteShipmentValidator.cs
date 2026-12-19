namespace Shipping.Application.Features.Shipments.Commands.DeleteShipment;

public sealed class DeleteShipmentValidator : AbstractValidator<DeleteShipmentCommand>
{
    public DeleteShipmentValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома відправка.");
    }
}
