namespace Shipping.Application.Features.Shipments.Shared;

/// <summary>
/// The fields of «Відправка» (SHP-001 R-03): the waybill, when and how many seats, a comment and the client's address it
/// went to, and which of the client's legal entities received it (CP-004).
/// </summary>
public sealed record ShipmentInput(string? WaybillNumber, DateOnly SentOn, int Seats, string? Comment, Guid AddressId,
    Guid? LegalEntityId = null);
