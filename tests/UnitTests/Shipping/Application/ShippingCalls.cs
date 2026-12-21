using Ardalis.Result;
using Shipping.Application.Features.Addresses.Commands.CreateDeliveryAddress;
using Shipping.Application.Features.Addresses.Commands.DeleteDeliveryAddress;
using Shipping.Application.Features.Addresses.Commands.SetDefaultDeliveryAddress;
using Shipping.Application.Features.Addresses.Commands.UpdateDeliveryAddress;
using Shipping.Application.Features.Addresses.Queries.GetCustomerAddresses;
using Shipping.Application.Features.Addresses.Shared;
using Shipping.Application.Features.Shipments.Commands.CreateShipment;
using Shipping.Application.Features.Shipments.Commands.DeleteShipment;
using Shipping.Application.Features.Shipments.Commands.UpdateShipment;
using Shipping.Application.Features.Shipments.Queries.GetCustomerShipments;
using Shipping.Application.Features.Shipments.Shared;
using Shipping.Application.Features.Shipments.Shared.Reading;
using Shipping.Application.Features.Tracking.Commands.RefreshShipmentStatus;
using Shipping.Application.Features.Tracking.Commands.SyncShipmentStatuses;
using Shipping.Application.Features.Tracking.Queries.GetShippingStatus;
using Shipping.Infrastructure.Persistence.Repositories;

namespace UnitTests.Shipping.Application;

/// <summary>Each use case in its own unit of work, as each request has.</summary>
internal static class ShippingCalls
{
    public static async Task<Result<DeliveryAddressDto>> AddAddressAsync(this ShippingTestHarness h, Guid customer,
        AddressInput input, Guid? requestId = null)
    {
        await using var db = h.NewContext();
        return await new CreateDeliveryAddressHandler(new AddressBookRepository(db), h.Customers, db, h.Time)
            .Handle(new CreateDeliveryAddressCommand(customer, input, requestId), CancellationToken.None);
    }

    public static async Task<Result<DeliveryAddressDto>> ChangeAddressAsync(this ShippingTestHarness h, Guid id,
        AddressInput input)
    {
        await using var db = h.NewContext();
        return await new UpdateDeliveryAddressHandler(new AddressBookRepository(db), db, h.Time)
            .Handle(new UpdateDeliveryAddressCommand(id, input), CancellationToken.None);
    }

    public static async Task<Result> MakeDefaultAsync(this ShippingTestHarness h, Guid id)
    {
        await using var db = h.NewContext();
        return await new SetDefaultDeliveryAddressHandler(new AddressBookRepository(db), db, h.Time)
            .Handle(new SetDefaultDeliveryAddressCommand(id), CancellationToken.None);
    }

    public static async Task<Result> DeleteAddressAsync(this ShippingTestHarness h, Guid id)
    {
        await using var db = h.NewContext();
        return await new DeleteDeliveryAddressHandler(new AddressBookRepository(db), db, h.Time)
            .Handle(new DeleteDeliveryAddressCommand(id), CancellationToken.None);
    }

    public static async Task<Result<IReadOnlyList<DeliveryAddressDto>>> AddressesAsync(this ShippingTestHarness h,
        Guid customer)
    {
        await using var db = h.NewContext();
        return await new GetCustomerAddressesHandler(h.Customers, db)
            .Handle(new GetCustomerAddressesQuery(customer), CancellationToken.None);
    }

    public static async Task<Result<ShipmentDto>> AddShipmentAsync(this ShippingTestHarness h, Guid customer,
        ShipmentInput input, Guid? requestId = null)
    {
        await using var db = h.NewContext();
        return await new CreateShipmentHandler(new ShipmentRepository(db), h.Customers, db, h.Time)
            .Handle(new CreateShipmentCommand(customer, input, requestId), CancellationToken.None);
    }

    public static async Task<Result<ShipmentDto>> ChangeShipmentAsync(this ShippingTestHarness h, Guid id,
        ShipmentInput input)
    {
        await using var db = h.NewContext();
        return await new UpdateShipmentHandler(new ShipmentRepository(db), h.Customers, db, h.Time)
            .Handle(new UpdateShipmentCommand(id, input), CancellationToken.None);
    }

    public static async Task<Result> DeleteShipmentAsync(this ShippingTestHarness h, Guid id)
    {
        await using var db = h.NewContext();
        return await new DeleteShipmentHandler(new ShipmentRepository(db), db)
            .Handle(new DeleteShipmentCommand(id), CancellationToken.None);
    }

    public static async Task<Result<ShipmentsPageDto>> ShipmentsAsync(this ShippingTestHarness h, Guid customer,
        ShipmentFilter filter = ShipmentFilter.All)
    {
        await using var db = h.NewContext();
        return await new GetCustomerShipmentsHandler(h.Customers, h.Settings, db)
            .Handle(new GetCustomerShipmentsQuery(customer, filter), CancellationToken.None);
    }

    public static async Task<Result<ShipmentDto>> RefreshAsync(this ShippingTestHarness h, Guid id)
    {
        await using var db = h.NewContext();
        return await new RefreshShipmentStatusHandler(new ShipmentRepository(db), h.Settings, h.NovaPoshta, db, h.Time)
            .Handle(new RefreshShipmentStatusCommand(id), CancellationToken.None);
    }

    public static async Task<Result<SyncShipmentStatusesResponse>> SyncAsync(this ShippingTestHarness h)
    {
        await using var db = h.NewContext();
        return await new SyncShipmentStatusesHandler(h.Settings, h.NovaPoshta, new ShipmentRepository(db),
                new TrackingSyncRepository(db), db, h.Time)
            .Handle(new SyncShipmentStatusesCommand(), CancellationToken.None);
    }

    public static async Task<Result<ShippingStatusDto>> StatusAsync(this ShippingTestHarness h)
    {
        await using var db = h.NewContext();
        return await new GetShippingStatusHandler(h.Settings, db, h.Time)
            .Handle(new GetShippingStatusQuery(), CancellationToken.None);
    }
}
