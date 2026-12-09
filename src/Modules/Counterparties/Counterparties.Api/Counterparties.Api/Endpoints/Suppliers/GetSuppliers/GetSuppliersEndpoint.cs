using Counterparties.Application.Features.Suppliers.Queries.GetSuppliers;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Suppliers.GetSuppliers;

internal static class GetSuppliersEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync)
            .WithSummary("List suppliers")
            .Produces<List<SupplierRowDTO>>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetSuppliersQuery(), cancellationToken)).ToHttpResult();
}
