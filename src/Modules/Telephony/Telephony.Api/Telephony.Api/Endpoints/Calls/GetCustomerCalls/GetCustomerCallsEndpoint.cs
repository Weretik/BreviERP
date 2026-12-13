using Telephony.Application.Features.Calls.Queries.GetCustomerCalls;

namespace Telephony.Api.Endpoints.Calls.GetCustomerCalls;

internal static class GetCustomerCallsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("customers/{customerId:guid}/calls", HandleAsync).WithName("getCustomerCalls")
            .WithSummary("A page of a client's calls, newest first")
            .WithDescription("Client card tab «Дзвінки» (TEL-001 R-06), page access:calls. The calls of every phone of " +
                             "the client's contacts, matched by the last 9 digits. kind: all (default), incoming, " +
                             "outgoing or missed (incoming and not answered). connected and hasPhones explain an empty list.")
            .Produces<CustomerCallsDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(
        Guid customerId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken,
        string? kind = null,
        int page = 1,
        int pageSize = GetCustomerCallsQuery.DefaultPageSize) =>
        (await sender.Send(new GetCustomerCallsQuery(customerId, Kind(kind), page, pageSize), cancellationToken))
        .ToHttpResult();

    /// <summary>The filter by name; an unknown name fails the validator with its Ukrainian message.</summary>
    private static CallKind Kind(string? kind) => kind?.Trim().ToLowerInvariant() switch
    {
        null or "" or "all" => CallKind.All,
        "incoming" => CallKind.Incoming,
        "outgoing" => CallKind.Outgoing,
        "missed" => CallKind.Missed,
        _ => (CallKind)(-1)
    };
}
