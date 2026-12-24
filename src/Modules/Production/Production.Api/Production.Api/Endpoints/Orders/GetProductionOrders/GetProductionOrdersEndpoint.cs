using Production.Application.Features.Orders.Queries.GetProductionOrders.Results;
using Production.Application.Features.Orders.Queries.GetProductionOrders;
using Production.Application.Features.Orders.Shared;
using Production.Application.Features.Orders.Shared.Filtering;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Orders.GetProductionOrders;

internal static class GetProductionOrdersEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getProductionOrders")
            .WithSummary("Not deleted orders, newest number first unless sorted; counts by status ignore the status filter, the stage conveyor and attention take «Нове» orders and ignore the status and stage filters")
            .Produces<ProductionOrderPageResponse>();

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, [FromServices] ISender sender, string? search = null,
        string? status = null, string? manager = null, DateOnly? dueTo = null, string? stage = null, int page = 1,
        int pageSize = 50, Guid? customerPublicId = null, long? quoteId = null, string? client = null, DateOnly? from = null,
        DateOnly? to = null, string? model = null, string? fabric = null, string? color = null, string? season = null,
        string? sort = null, int? managerUserId = null, CancellationToken cancellationToken = default) =>
        (await sender.Send(
            new GetProductionOrdersQuery(search, status, manager, dueTo, page, pageSize, stage, null, quoteId,
                new ProductionOrderFilters(client, from, to, model, fabric, color, season), sort, managerUserId, customerPublicId)
            {
                SeesWork = user.Actor() is { SeesWork: true }
            },
            cancellationToken)).ToHttpResult();
}
