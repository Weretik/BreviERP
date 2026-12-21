using ActivityLog.Contracts.Activity;
using Shipping.Domain.Shipments.Events;

namespace Shipping.Application.Features.Activity.EventHandlers;

/// <summary>
/// How shipment actions read in «Журнал дій» (ACT-001, SHP-001 R-04). Status updates from Nova Poshta are not a person's
/// action and raise no event.
/// </summary>
public sealed class ShipmentActivity : IActivityDescriber
{
    public const string Subject = "shipment";
    public const string SubjectTitle = "Відправка";

    public ActivityDescription? Describe(object domainEvent) => domainEvent is ShipmentRecorded e
        ? e.Kind switch
        {
            ShipmentChange.Added => Of(ActivityActions.Created, e, e.After.Address.Title, []),
            ShipmentChange.Changed when e.Before is { } before => Changes(before, e.After) is { Any: true } changes
                ? Of(ActivityActions.Changed, e, null, changes.Items)
                : null,
            ShipmentChange.Removed => Of(ActivityActions.Deleted, e, e.After.Address.Title, []),
            _ => null
        }
        : null;

    private static ActivityChanges Changes(ShipmentSnapshot before, ShipmentSnapshot after) => new ActivityChanges()
        .Add("ТТН", before.WaybillNumber, after.WaybillNumber)
        .Add("Дата відправки", before.Details.SentOn, after.Details.SentOn)
        .Add("Місць", before.Details.Seats, after.Details.Seats)
        .Add("Коментар", before.Details.Comment, after.Details.Comment)
        .Add("Адреса", before.Address.Title, after.Address.Title)
        .Add("Отримувач", before.Address.RecipientName, after.Address.RecipientName)
        .Add("Юрособа", before.LegalEntity, after.LegalEntity);

    private static ActivityDescription Of(string action, ShipmentRecorded e, string? summary,
        IReadOnlyList<ActivityChangeItem> changes) =>
        new(action, Subject, SubjectTitle, e.ShipmentId.Value.ToString(), "ТТН " + e.After.WaybillNumber, summary,
            changes, "Shipping");
}
