using Accounting.Application.Features.Receivables.Queries.GetCustomerSettlement;

namespace Accounting.Api.Endpoints.Receivables.GetCustomerSettlement;

internal static class GetCustomerSettlementEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("customers/{customerId:guid}/settlement", HandleAsync).WithName("getCustomerSettlement")
            .WithSummary("Get the client debt from the start date")
            .WithDescription("Page access:counterparties. «Взаєморозрахунки» of a client card in UAH kopecks.")
            .RequireAuthorization(ReceivablesAccess.Settlement)
            .Produces<CustomerSettlementResponse>();

    private static async Task<IResult> HandleAsync(Guid customerId, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetCustomerSettlementQuery(customerId), cancellationToken)).ToHttpResult();
}
