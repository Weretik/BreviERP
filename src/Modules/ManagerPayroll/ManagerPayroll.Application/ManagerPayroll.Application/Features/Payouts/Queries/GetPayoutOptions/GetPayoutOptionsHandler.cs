namespace ManagerPayroll.Application.Features.Payouts.Queries.GetPayoutOptions;

public sealed class GetPayoutOptionsHandler(IPayrollExpenseBook expenses)
    : IQueryHandler<GetPayoutOptionsQuery, Result<PayoutChoices>>
{
    public async ValueTask<Result<PayoutChoices>> Handle(GetPayoutOptionsQuery query, CancellationToken cancellationToken) =>
        Result.Success(await expenses.GetChoicesAsync(cancellationToken));
}
