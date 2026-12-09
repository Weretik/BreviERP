using Catalog.Application.Features.Product.Commands.RemoveSewingPassport;
using Catalog.Application.Features.Product.Shared.Passports;

namespace Catalog.Api.Endpoints.Passports.RemoveSewingPassport;

internal static class RemoveSewingPassportEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("", HandleAsync).WithName("removeSewingPassport")
            .WithSummary("Removes the passport from a sewing model; the PDF stays in the library")
            .WithDescription("Needs «Товари» delete. Removing a missing passport succeeds and changes nothing.")
            .Produces<SewingPassportResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(int id, [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new RemoveSewingPassportCommand(id), cancellationToken)).ToHttpResult();
}
