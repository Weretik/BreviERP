namespace Accounting.Application.Features.Payments.Queries.GetFinanceExpensesByRequests;

public sealed class GetFinanceExpensesByRequestsValidator : AbstractValidator<GetFinanceExpensesByRequestsQuery>
{
    public GetFinanceExpensesByRequestsValidator()
    {
        RuleFor(x => x.RequestIds).NotNull();
        RuleForEach(x => x.RequestIds).NotEmpty();
    }
}
