using ActivityLog.Contracts.Activity;
using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Ardalis.Specification;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Application.Features.Activity.EventHandlers;
using Counterparties.Application.Features.Suppliers.Commands.CreateSupplier;
using Counterparties.Domain.Suppliers;
using Moq;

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

    [Test]
    public async Task Creating_a_supplier_with_every_field_gives_one_entry_and_one_save()
    {
        var repository = new Mock<ISupplierRepository>();
        Supplier? added = null;
        repository.Setup(x => x.AnyAsync(It.IsAny<ISpecification<Supplier>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        repository.Setup(x => x.AddAsync(It.IsAny<Supplier>(), It.IsAny<CancellationToken>()))
            .Callback<Supplier, CancellationToken>((x, _) => added = x)
            .ReturnsAsync((Supplier x, CancellationToken _) => x);

        var result = await new CreateSupplierHandler(repository.Object).Handle(new CreateSupplierCommand(
            new CreateSupplierCommandRequest(7, "Спецтекстиль, ТОВ", "https://st.ua", "Олена", null, "Нотатка",
                "info@st.ua", "Тканини", IsActive: false)), CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        var events = ((IHasDomainEvents)added!).DomainEvents;
        Assert.That(events, Has.Count.EqualTo(1));
        Assert.That(new SupplierActivity().Describe(events.Single())!.Action, Is.EqualTo(ActivityActions.Created));
        repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void A_save_without_a_change_is_not_listed()
    {
        var supplier = Supplier.Create(new SupplierId(7), "Спецтекстиль, ТОВ", notes: "Нотатка").Value;
        ((IHasDomainEvents)supplier).ClearDomainEvents();

        supplier.Update("Спецтекстиль, ТОВ", notes: "Нотатка");
        supplier.SetNotes(" Нотатка ");
        supplier.SetActive(true);

        Assert.That(((IHasDomainEvents)supplier).DomainEvents, Is.Empty);
    }

    [Test]
    public void Several_changes_in_one_save_are_one_entry_with_the_name_before()
    {
        var supplier = Supplier.Create(new SupplierId(7), "Спецтекстиль").Value;
        ((IHasDomainEvents)supplier).ClearDomainEvents();

        supplier.Update("Спецтекстиль, ТОВ", notes: "Нова");
        supplier.SetActive(false);

        var entry = Last(supplier);
        Assert.That(((IHasDomainEvents)supplier).DomainEvents, Has.Count.EqualTo(1));
        Assert.That(entry!.Action, Is.EqualTo(ActivityActions.Changed));
        Assert.That(entry.Changes.Single().From, Is.EqualTo("Спецтекстиль"));
    }
}
