using Production.Application.Features.Orders.Shared.Validation;

namespace Production.Application.Features.Work.Commands.RecalculateProductionWork;

public sealed class RecalculateProductionWorkValidator : AbstractValidator<RecalculateProductionWorkCommand>
{
    public RecalculateProductionWorkValidator()
    {
        RuleFor(x => x.Actor).ValidActor();
        RuleFor(x => x.OrderId).GreaterThan(0);
        RuleFor(x => x.ItemId).GreaterThan(0);
    }
}
