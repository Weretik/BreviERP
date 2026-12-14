using Production.Application.Features.Passports.Queries.GetProductionOrderPassports;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Passports.GetProductionOrderPassports;

internal static class GetProductionOrderPassportsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:int}/passports", HandleAsync).WithName("getProductionOrderPassports")
            .WithSummary("Which items of a task have a model passport, for the print")
            .WithDescription("Page production-orders. Items in card order; an item without a passport has hasPassport=false so the print names its model and still prints the task sheet. An order moved from the old «Цех» without a Catalog product finds the model by its code.")
            .Produces<ProductionOrderPassportsResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(int id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetProductionOrderPassportsQuery(id), cancellationToken)).ToHttpResult();
}
