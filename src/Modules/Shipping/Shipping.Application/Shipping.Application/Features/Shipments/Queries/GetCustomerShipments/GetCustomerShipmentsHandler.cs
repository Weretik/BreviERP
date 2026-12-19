using Shipping.Application.Abstractions.Customers;
using Shipping.Application.Abstractions.NovaPoshta;
using Shipping.Application.Features.Shipments.Shared;
using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Application.Features.Shipments.Queries.GetCustomerShipments;

/// <summary>Reads the client's shipments as a projection, paged in SQL on the (CustomerId, SentOn) index.</summary>
public sealed class GetCustomerShipmentsHandler(ICustomerLookup customers, INovaPoshtaSettings settings, IShippingDbContext db)
    : IQueryHandler<GetCustomerShipmentsQuery, Result<ShipmentsPageDto>>
{
    public async ValueTask<Result<ShipmentsPageDto>> Handle(GetCustomerShipmentsQuery query,
        CancellationToken cancellationToken)
    {
        if (await customers.FindIdAsync(query.CustomerId, cancellationToken) is not { } customerId)
            return Result.NotFound(ShipmentMessages.CustomerNotFound);
        var rows = Filter(db.Shipments.AsNoTracking().Where(x => x.CustomerId == customerId), query.Filter);
        var total = await rows.CountAsync(cancellationToken);
        var page = await rows.OrderByDescending(x => x.Details.SentOn).ThenByDescending(x => x.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).Select(ShipmentDto.Projection)
            .ToListAsync(cancellationToken);
        return Result.Success(new ShipmentsPageDto(page, query.Page, query.PageSize,
            total, settings.Configured));
    }

    private static IQueryable<Shipment> Filter(IQueryable<Shipment> rows, ShipmentFilter filter) => filter switch
    {
        ShipmentFilter.Active => rows.Where(x => x.State != TrackingState.Received && x.State != TrackingState.Returned
                                                  && x.State != TrackingState.Deleted),
        ShipmentFilter.Received => rows.Where(x => x.State == TrackingState.Received),
        _ => rows
    };
}
