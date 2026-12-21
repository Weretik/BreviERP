namespace Shipping.Application.Features.Shipments.Shared;

/// <summary>The shape of <see cref="ShipmentInput"/>; the domain checks the rest with the same Ukrainian messages.</summary>
public sealed class ShipmentInputValidator : AbstractValidator<ShipmentInput>
{
    public ShipmentInputValidator()
    {
        RuleFor(x => x.WaybillNumber).NotEmpty().WithMessage("Вкажіть номер ТТН.");
        RuleFor(x => x.SentOn).NotEqual(default(DateOnly)).WithMessage("Вкажіть дату відправки.");
        RuleFor(x => x.Seats).InclusiveBetween(1, ShipmentDetails.MaxSeats)
            .WithMessage($"Кількість місць — від 1 до {ShipmentDetails.MaxSeats}.");
        RuleFor(x => x.Comment).MaximumLength(ShipmentDetails.CommentMaxLength)
            .WithMessage($"Коментар — до {ShipmentDetails.CommentMaxLength} символів.");
        RuleFor(x => x.AddressId).NotEqual(Guid.Empty).WithMessage("Оберіть адресу доставки.");
        RuleFor(x => x.LegalEntityId).NotEqual(Guid.Empty).When(x => x.LegalEntityId is not null)
            .WithMessage("Невідома юрособа.");
    }
}
