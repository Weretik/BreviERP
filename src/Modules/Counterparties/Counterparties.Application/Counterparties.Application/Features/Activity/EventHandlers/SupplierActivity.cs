using ActivityLog.Contracts.Activity;
using Counterparties.Domain.Suppliers;

namespace Counterparties.Application.Features.Activity.EventHandlers;

/// <summary>
/// How suppliers read in «Журнал дій» (ACT-001), as they did in «Довідники»: created, changed (name as «was → became»),
/// deleted. Imports and the KeepinCRM supplier sync are not listed.
/// </summary>
public sealed class SupplierActivity : IActivityDescriber
{
    public const string Subject = "supplier";

    public ActivityDescription? Describe(object domainEvent)
    {
        if (domainEvent is not SupplierRecorded e) return null;
        var action = e.Action switch
        {
            SupplierAction.Created => ActivityActions.Created,
            SupplierAction.Deleted => ActivityActions.Deleted,
            _ => ActivityActions.Changed,
        };
        var name = e.Supplier.Name;
        var changes = e.Action == SupplierAction.Changed
            ? new ActivityChanges().Add("Назва", e.NameBefore ?? name, name).Items
            : [];
        return new ActivityDescription(action, Subject, "Постачальник",
            e.Supplier.Id.Value.ToString(CultureInfo.InvariantCulture), name, null, changes, CounterpartiesModule.Name);
    }
}
