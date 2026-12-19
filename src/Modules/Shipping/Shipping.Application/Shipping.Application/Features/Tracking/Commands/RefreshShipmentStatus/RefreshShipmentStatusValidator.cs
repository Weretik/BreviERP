namespace Shipping.Application.Features.Tracking.Commands.RefreshShipmentStatus;

public sealed class RefreshShipmentStatusValidator : AbstractValidator<RefreshShipmentStatusCommand>
{
    public RefreshShipmentStatusValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідома відправка.");
    }
}
