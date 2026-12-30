namespace Accounting.Application.Features.Payments.Queries.GetFinanceExpensesByRequests;

/// <summary>Operations written for other modules, by the request id each gave; voided ones too, unknown ids left out.</summary>
public sealed record GetFinanceExpensesByRequestsQuery(IReadOnlyCollection<Guid> RequestIds)
    : IQuery<Result<IReadOnlyList<RequestedFinanceExpense>>>;

/// <summary>The operation of a request with what voiding it needs.</summary>
public sealed record RequestedFinanceExpense(Guid RequestId, Guid Id, int Version, bool IsActive);
