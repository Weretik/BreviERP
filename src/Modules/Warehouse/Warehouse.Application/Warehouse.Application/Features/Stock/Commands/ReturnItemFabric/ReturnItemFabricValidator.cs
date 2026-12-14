using Warehouse.Domain.Stock;
using Warehouse.Domain.Stock.Movements;
using Warehouse.Application.Features.Stock.Shared;

namespace Warehouse.Application.Features.Stock.Commands.ReturnItemFabric;

public sealed class ReturnItemFabricValidator : AbstractValidator<ReturnItemFabricCommand>
{
    public ReturnItemFabricValidator()
    {
        RuleFor(x => x.Actor).ValidActor();
        RuleFor(x => x.OrderId).GreaterThan(0);
        RuleFor(x => x.ItemId).GreaterThan(0);
        RuleFor(x => x.Input).NotNull();
        When(x => x.Input is not null, () =>
        {
            RuleFor(x => x.Input.OperationId).OperationId();
            RuleFor(x => x.Input.FabricCode).NotEmpty().WithMessage("Оберіть тканину, яку повертають.")
                .MaximumLength(FabricStock.CodeMaxLength);
            RuleFor(x => x.Input.Color).NotEmpty().WithMessage("Оберіть колір, який повертають.")
                .MaximumLength(StockColor.MaxLength);
            RuleFor(x => x.Input.Meters).PositiveMeters();
            RuleFor(x => x.Input.ReturnedOn).OperationDate();
            RuleFor(x => x.Input.Note).MaximumLength(FabricMovement.NoteMaxLength);
        });
    }
}
