using ActivityLog.Contracts.Activity;
using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Counterparties.Application.Features.Activity.EventHandlers;
using Counterparties.Domain.Suppliers;

namespace UnitTests.Counterparties.Suppliers;

/// <summary>Suppliers in «Журнал дій» after the move to «Контрагенти» (CP-001 R-06).</summary>
public sealed class SupplierActivityTests
{
    private static ActivityDescription? Last(IHasDomainEvents source) =>
        new SupplierActivity().Describe(source.DomainEvents.Last());

    [Test]
    public void A_new_supplier_is_listed_once_as_created_by_counterparties()
    {
        var supplier = Supplier.Create(new SupplierId(7), "Спецтекстиль, ТОВ").Value;

        Assert.That(((IHasDomainEvents)supplier).DomainEvents, Has.Count.EqualTo(1));
        var entry = Last(supplier);
        Assert.That(entry!.Action, Is.EqualTo(ActivityActions.Created));
        Assert.That(entry.SubjectType, Is.EqualTo("supplier"));
        Assert.That(entry.SourceModule, Is.EqualTo("Counterparties"));
    }

    [Test]
    public void Deleting_a_supplier_is_listed_with_its_name()
    {
        var supplier = Supplier.Create(new SupplierId(7), "Спецтекстиль, ТОВ").Value;

        supplier.MarkDeleted();

        var entry = Last(supplier);
        Assert.That(entry!.Action, Is.EqualTo(ActivityActions.Deleted));
        Assert.That(entry.SubjectTitle, Is.EqualTo("Спецтекстиль, ТОВ"));
        Assert.That(entry.SubjectTypeTitle, Is.EqualTo("Постачальник"));
    }
}
