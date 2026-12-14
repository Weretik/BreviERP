using Warehouse.Api.Access;
using Warehouse.Api.Endpoints.OrderItemFabric.CreateFabricIssue;
using Warehouse.Api.Endpoints.OrderItemFabric.GetFabricAvailability;
using Warehouse.Api.Endpoints.OrderItemFabric.GetProductionItemFabric;
using Warehouse.Api.Endpoints.OrderItemFabric.ReturnItemFabric;
using Warehouse.Api.Endpoints.OrderItemFabric.ReverseFabricIssue;

namespace Warehouse.Api.Endpoints.OrderItemFabric;

/// <summary>Tab «Тканина» of an item of «Виробничі завдання»: plan by colour, «Видати», «Сторно видачі» and «Повернути на склад».</summary>
internal static class OrderItemFabricEndpoints
{
    public static IEndpointRouteBuilder MapOrderItemFabricEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/warehouse/orders").RequireAuthorization(WarehouseAccess.ProductionOrders)
            .WithTags("OrderItemFabric");
        GetProductionItemFabricEndpoint.Map(group);
        GetFabricAvailabilityEndpoint.Map(group);
        CreateFabricIssueEndpoint.Map(group);
        ReverseFabricIssueEndpoint.Map(group);
        ReturnItemFabricEndpoint.Map(group);
        return app;
    }
}
