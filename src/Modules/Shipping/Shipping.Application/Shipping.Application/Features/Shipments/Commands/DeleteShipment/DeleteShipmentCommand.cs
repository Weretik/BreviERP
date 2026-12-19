namespace Shipping.Application.Features.Shipments.Commands.DeleteShipment;

/// <summary>Removes a shipment, for a waybill typed by mistake (SHP-001 R-04).</summary>
public sealed record DeleteShipmentCommand(Guid Id) : ICommand<Result>;
