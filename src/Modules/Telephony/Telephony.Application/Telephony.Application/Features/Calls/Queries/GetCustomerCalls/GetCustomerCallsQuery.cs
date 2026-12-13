namespace Telephony.Application.Features.Calls.Queries.GetCustomerCalls;

/// <summary>A page of the calls of a client's contact phones, newest first (TEL-001 R-06).</summary>
public sealed record GetCustomerCallsQuery(
    Guid CustomerId,
    CallKind Kind = CallKind.All,
    int Page = 1,
    int PageSize = GetCustomerCallsQuery.DefaultPageSize) : IQuery<Result<CustomerCallsDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
