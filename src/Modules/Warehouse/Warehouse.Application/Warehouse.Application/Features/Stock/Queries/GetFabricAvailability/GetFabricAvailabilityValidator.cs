using Warehouse.Application.Abstractions;
using Warehouse.Application.Features.Stock.Shared;

namespace Warehouse.Application.Features.Stock.Queries.GetFabricAvailability;

public sealed class GetFabricAvailabilityValidator : AbstractValidator<GetFabricAvailabilityQuery>
{
    public const int MaxPairs = 60;

    public GetFabricAvailabilityValidator()
    {
        RuleFor(x => x.Actor).ValidActor();
        RuleFor(x => x.Pairs).NotNull().WithMessage("Вкажіть тканини й кольори.")
            .Must(x => x is null || x.Count <= MaxPairs).WithMessage($"Не більше {MaxPairs} тканин за раз.");
        RuleForEach(x => x.Pairs).ChildRules(pair =>
        {
            pair.RuleFor(x => x.FabricCode).NotEmpty().WithMessage("Вкажіть код тканини.").MaximumLength(40)
                .WithMessage("Код тканини задовгий.");
            pair.RuleFor(x => x.Color).MaximumLength(80).WithMessage("Колір задовгий.");
        });
    }
}
