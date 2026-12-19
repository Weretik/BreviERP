using Counterparties.Application.Features.Customers.Commands.DeleteCustomerFile;

namespace Counterparties.Api.Endpoints.Customers.DeleteCustomerFile;

/// <summary>Deletes a client file (CP-003 R-04). A cheap signed-in write under the global soft limit.</summary>
internal static class DeleteCustomerFileEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("{fileId:guid}", HandleAsync)
            .WithSummary("Delete a customer file")
            .WithDescription("Action Edit of «Контрагенти», for every client. Hides the file at once, writes «Файл видалено» to the card's history and removes it from the CDN. A repeat is 404.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, Guid fileId, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        if (CustomerActorClaims.Read(user) is not { } actor) return Results.Forbid();
        var result = await sender.Send(new DeleteCustomerFileCommand(customerId, fileId, actor), cancellationToken);
        return result.IsSuccess ? Results.NoContent() : result.ToHttpResult();
    }
}
