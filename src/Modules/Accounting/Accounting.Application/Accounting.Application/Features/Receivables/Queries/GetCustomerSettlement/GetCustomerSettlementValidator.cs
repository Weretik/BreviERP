namespace Accounting.Application.Features.Receivables.Queries.GetCustomerSettlement;

public sealed class GetCustomerSettlementValidator : AbstractValidator<GetCustomerSettlementQuery>
{
    public GetCustomerSettlementValidator() =>
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
}
