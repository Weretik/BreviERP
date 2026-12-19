using ActivityLog.Contracts.Activity;
using Shipping.Domain.Addresses.Events;

namespace Shipping.Application.Features.Activity.EventHandlers;

/// <summary>How delivery address actions read in «Журнал дій» (ACT-001, SHP-001 R-04).</summary>
public sealed class AddressActivity : IActivityDescriber
{
    public const string Subject = "delivery-address";
    public const string SubjectTitle = "Адреса доставки";

    public ActivityDescription? Describe(object domainEvent) => domainEvent is DeliveryAddressRecorded e
        ? e.Kind switch
        {
            AddressChange.Added => Of(ActivityActions.Created, e, "Клієнт №" + e.CustomerId.Value, []),
            AddressChange.Changed when e.Before is { } before => Changes(before, e.Content) is { Any: true } changes
                ? Of(ActivityActions.Changed, e, null, changes.Items)
                : null,
            AddressChange.MadeDefault => Of(ActivityActions.Changed, e, "Зроблено основною адресою", []),
            AddressChange.Removed => Of(ActivityActions.Deleted, e, "Клієнт №" + e.CustomerId.Value, []),
            _ => null
        }
        : null;

    internal static ActivityChanges Changes(AddressContent before, AddressContent after) => new ActivityChanges()
        .Add("Адреса", before.Title, after.Title)
        .Add("Отримувач", before.RecipientName, after.RecipientName)
        .Add("Телефон", before.RecipientPhone, after.RecipientPhone)
        .Add("Назва", before.Label, after.Label)
        .Add("Коментар", before.Comment, after.Comment);

    private static ActivityDescription Of(string action, DeliveryAddressRecorded e, string? summary,
        IReadOnlyList<ActivityChangeItem> changes) =>
        new(action, Subject, SubjectTitle, e.AddressId.Value.ToString(), e.Content.Title, summary, changes, "Shipping");
}
