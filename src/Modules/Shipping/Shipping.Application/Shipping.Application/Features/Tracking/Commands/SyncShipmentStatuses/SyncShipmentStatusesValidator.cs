namespace Shipping.Application.Features.Tracking.Commands.SyncShipmentStatuses;

public sealed class SyncShipmentStatusesValidator : AbstractValidator<SyncShipmentStatusesCommand>
{
    public SyncShipmentStatusesValidator()
    {
        RuleFor(x => x.Limit).InclusiveBetween(1, SyncShipmentStatusesCommand.MaxLimit)
            .WithMessage($"За один запуск можна перевірити від 1 до {SyncShipmentStatusesCommand.MaxLimit} відправок.");
    }
}
