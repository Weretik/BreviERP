using Warehouse.Application.Features.Stock.Queries.GetFabricAvailability;
using Warehouse.Application.Features.Stock.Shared;
using BuildingBlocks.Api.Errors;
using Microsoft.AspNetCore.RateLimiting;

namespace Warehouse.Api.Endpoints.OrderItemFabric.GetFabricAvailability;

/// <summary>What the stock can give a new task for the fabrics and colours being filled in on «Нове завдання».</summary>
internal static class GetFabricAvailabilityEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("fabric-availability", HandleAsync).WithName("getFabricAvailability")
            .RequireRateLimiting("HeavyOperation")
            .WithSummary("Stock, held by open tasks and free for the asked fabric and colour pairs; reads only").Produces<FabricAvailabilityResponse>();

    /// <param name="pair">Each as «CODE|колір»; the colour may be empty.</param>
    private static async Task<IResult> HandleAsync([FromQuery] string[] pair, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        user.WarehouseActor() is { } actor
            ? (await sender.Send(new GetFabricAvailabilityQuery(actor, pair.Select(Ask).ToList()), cancellationToken))
            .ToHttpResult()
            : Results.Forbid();

    private static FabricAvailabilityAsk Ask(string text)
    {
        var at = text.IndexOf('|');
        return at < 0 ? new FabricAvailabilityAsk(text, string.Empty)
            : new FabricAvailabilityAsk(text[..at], text[(at + 1)..]);
    }
}
