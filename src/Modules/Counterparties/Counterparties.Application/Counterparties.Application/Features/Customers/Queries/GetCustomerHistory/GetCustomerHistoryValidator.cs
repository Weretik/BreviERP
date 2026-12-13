namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory;

public sealed class GetCustomerHistoryValidator : AbstractValidator<GetCustomerHistoryQuery>
{
    public GetCustomerHistoryValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Сторінка — від 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, GetCustomerHistoryQuery.MaxPageSize)
            .WithMessage($"На сторінці — від 1 до {GetCustomerHistoryQuery.MaxPageSize} записів.");
    }
}
