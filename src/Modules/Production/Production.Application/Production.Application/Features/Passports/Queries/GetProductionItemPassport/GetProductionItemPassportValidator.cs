namespace Production.Application.Features.Passports.Queries.GetProductionItemPassport;

public sealed class GetProductionItemPassportValidator : AbstractValidator<GetProductionItemPassportQuery>
{
    public GetProductionItemPassportValidator()
    {
        RuleFor(x => x.OrderId).GreaterThan(0);
        RuleFor(x => x.ItemId).GreaterThan(0);
    }
}
