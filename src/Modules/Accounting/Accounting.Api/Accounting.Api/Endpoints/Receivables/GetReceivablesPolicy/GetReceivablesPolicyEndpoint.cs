using Accounting.Application.Features.Receivables.Queries.GetReceivablesPolicy;
using Accounting.Application.Features.Receivables.Shared;

namespace Accounting.Api.Endpoints.Receivables.GetReceivablesPolicy;

internal static class GetReceivablesPolicyEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("policy", HandleAsync).WithName("getReceivablesPolicy")
            .WithSummary("Get the start date of client debts")
            .WithDescription("Pages access:receivables-settings or access:counterparties. Version 0 while never set.")
            .RequireAuthorization(ReceivablesAccess.PolicyRead)
            .Produces<ReceivablesPolicyResponse>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetReceivablesPolicyQuery(), cancellationToken)).ToHttpResult();
}
