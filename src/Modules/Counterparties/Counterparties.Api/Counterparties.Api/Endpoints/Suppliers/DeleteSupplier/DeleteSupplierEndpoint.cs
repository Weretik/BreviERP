using Counterparties.Application.Features.Suppliers.Commands.DeleteSupplier;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Suppliers.DeleteSupplier;

internal static class DeleteSupplierEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("{id:int}", HandleAsync)
            .WithSummary("Delete a supplier")
            .WithDescription("409 while a fabric or accessory names the supplier (CP-001); switch it off instead.");

    private static async Task<IResult> HandleAsync(int id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new DeleteSupplierCommand(id), cancellationToken)).ToHttpResult();
}
