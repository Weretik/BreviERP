using Accounting.Application.Abstractions;
using Accounting.Domain.Movements;

namespace Accounting.Application.Features.Payments.Queries.GetFinanceExpensesByRequests;

public sealed class GetFinanceExpensesByRequestsHandler(IAccountingDbContext db)
    : IQueryHandler<GetFinanceExpensesByRequestsQuery, Result<IReadOnlyList<RequestedFinanceExpense>>>
{
    public async ValueTask<Result<IReadOnlyList<RequestedFinanceExpense>>> Handle(GetFinanceExpensesByRequestsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.RequestIds.Count == 0) return Result.Success<IReadOnlyList<RequestedFinanceExpense>>([]);
        var ids = query.RequestIds.Distinct().Select(x => (Guid?)x).ToList();
        var rows = await db.Transactions.AsNoTracking().Where(x => ids.Contains(x.RequestId))
            .Select(x => new { x.RequestId, x.Id, x.Version, x.Status }).ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<RequestedFinanceExpense>>(rows.Select(x => new RequestedFinanceExpense(
            x.RequestId!.Value, x.Id.Value, x.Version, x.Status == MovementStatus.Active)).ToArray());
    }
}
