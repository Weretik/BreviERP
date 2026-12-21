using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Shipping.Domain.Addresses.Content;
using Shipping.Domain.Shipments.Events;
using Shipping.Domain.Shipments.Tracking;

namespace Shipping.Domain.Shipments;

/// <summary>
/// A parcel sent to a client by Nova Poshta (SHP-001 R-03 – R-05): the waybill number (unique in Brevi), when, how many
/// seats, a copy of the delivery address taken when it was saved, and the latest status Nova Poshta gave. A person can
/// change it until it is received; a new waybill number forgets the old status. Statuses come only through
/// <see cref="ApplyStatus"/>.
/// </summary>
public sealed class Shipment : DomainEventSource, IAggregateRoot
{
    /// <summary>A waybill older than this is no longer asked about (Nova Poshta keeps tracking for months, we don't).</summary>
    public const int TrackingDays = 60;

    private Shipment()
    {
        WaybillNumber = string.Empty;
    }

    private Shipment(ShipmentId id, CustomerId customerId, DateTimeOffset now)
    {
        Id = id;
        CustomerId = customerId;
        WaybillNumber = string.Empty;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public ShipmentId Id { get; private set; }

    /// <summary>The client of «Контрагенти» (internal id, no foreign key across schemas).</summary>
    public CustomerId CustomerId { get; private set; }

    /// <summary>14 digits, checked by <see cref="Shipments.WaybillNumber"/>; unique among shipments.</summary>
    public string WaybillNumber { get; private set; }

    public ShipmentDetails Details { get; private set; }

    /// <summary>The delivery address as it was when the shipment was saved or last changed.</summary>
    public AddressContent Address { get; private set; }

    /// <summary>The client's legal entity it was sent to, as it was when chosen (CP-004 R-05); null when not chosen.</summary>
    public CustomerLegalEntityId? LegalEntityId { get; private set; }
    public string? LegalEntityName { get; private set; }
    public string? LegalEntityTaxCode { get; private set; }

    public TrackingState State { get; private set; }
    public string? StatusCode { get; private set; }
    public string? StatusText { get; private set; }
    public DateOnly? ScheduledOn { get; private set; }
    public DateTimeOffset? ReceivedAt { get; private set; }

    /// <summary>When Nova Poshta was last asked about this waybill; null when never.</summary>
    public DateTimeOffset? CheckedAt { get; private set; }

    /// <summary>The <c>requestId</c> of «Додати відправку» that made it; unique among shipments.</summary>
    public Guid? RequestId { get; private set; }

    public string? RequestHash { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public int Version { get; private set; }

    public bool IsFinal => TrackingStates.IsFinal(State);

    public static Shipment Create(CustomerId customerId, WaybillNumber waybill, ShipmentDetails details,
        AddressContent address, RequestKey? request, DateTimeOffset now, ShipmentLegalEntity? legalEntity = null)
    {
        var shipment = new Shipment(ShipmentId.New(now), customerId, now)
        {
            WaybillNumber = waybill.Value,
            Details = details,
            Address = address,
            RequestId = request?.Id,
            RequestHash = request?.Hash
        };
        shipment.SetLegalEntity(legalEntity);
        shipment.Raise(new ShipmentRecorded(shipment.Id, ShipmentChange.Added, shipment.Snapshot()));
        return shipment;
    }

    /// <summary>A person's change (R-04); false when nothing differs. A received shipment stays as it is.</summary>
    public DomainResult<bool> Edit(WaybillNumber waybill, ShipmentDetails details, AddressContent address,
        DateTimeOffset now, ShipmentLegalEntity? legalEntity = null)
    {
        if (State == TrackingState.Received) return ShipmentErrors.Received;
        var before = Snapshot();
        if (WaybillNumber == waybill.Value && Details == details && Address == address
            && LegalEntityId == legalEntity?.Id) return false;
        if (WaybillNumber != waybill.Value) ForgetStatus();
        WaybillNumber = waybill.Value;
        Details = details;
        Address = address;
        SetLegalEntity(legalEntity);
        UpdatedAt = now;
        Version++;
        Raise(new ShipmentRecorded(Id, ShipmentChange.Changed, Snapshot(), before));
        return true;
    }

    /// <summary>Raises the journal entry of a removal; the handler then deletes the row.</summary>
    public void MarkRemoved() => Raise(new ShipmentRecorded(Id, ShipmentChange.Removed, Snapshot()));

    /// <summary>
    /// What Nova Poshta said now (R-05): the check time always moves; the status, dates and <see cref="Version"/> only
    /// when they differ. True when the status changed.
    /// </summary>
    public bool ApplyStatus(WaybillStatus status, DateTimeOffset now)
    {
        CheckedAt = now;
        var state = status.State;
        if (State == state && StatusCode == status.Code && StatusText == status.Text
            && ScheduledOn == status.ScheduledOn && ReceivedAt == status.ReceivedAt) return false;
        State = state;
        StatusCode = status.Code;
        StatusText = status.Text;
        ScheduledOn = status.ScheduledOn;
        ReceivedAt = status.ReceivedAt;
        UpdatedAt = now;
        Version++;
        return true;
    }

    /// <summary>Not final and sent within <see cref="TrackingDays"/> days: the task asks Nova Poshta about it.</summary>
    public bool NeedsTracking(DateOnly today) => !IsFinal && Details.SentOn >= today.AddDays(-TrackingDays);

    public ShipmentSnapshot Snapshot() => new(WaybillNumber, Details, Address, LegalEntityName);

    private void SetLegalEntity(ShipmentLegalEntity? legalEntity)
    {
        LegalEntityId = legalEntity?.Id;
        LegalEntityName = legalEntity?.Name;
        LegalEntityTaxCode = legalEntity?.TaxCode;
    }

    private void ForgetStatus()
    {
        State = TrackingState.NotChecked;
        StatusCode = null;
        StatusText = null;
        ScheduledOn = null;
        ReceivedAt = null;
        CheckedAt = null;
    }
}
