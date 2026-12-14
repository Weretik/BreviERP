namespace Production.Application.Features.Passports.Queries.GetProductionOrderPassports;

public sealed class GetProductionOrderPassportsValidator : AbstractValidator<GetProductionOrderPassportsQuery>
{
    public GetProductionOrderPassportsValidator() => RuleFor(x => x.OrderId).GreaterThan(0);
}
