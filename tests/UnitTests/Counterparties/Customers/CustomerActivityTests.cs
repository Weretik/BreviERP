using Counterparties.Domain.Customers.History;
using ActivityLog.Contracts.Activity;
using BuildingBlocks.Domain.Events;
using Counterparties.Application.Features.Activity.EventHandlers;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;

namespace UnitTests.Counterparties.Customers;

/// <summary>Client actions read as «Журнал дій» entries (ACT-001).</summary>
public sealed class CustomerActivityTests
{
    private readonly CustomerActivity _describer = new();

    private static Customer NewCustomer() =>
        Customer.Create("organization", "ТОВ «Агро»", null, null, new UserId(1)).Value;

    private ActivityDescription? Last(IHasDomainEvents source) => _describer.Describe(source.DomainEvents.Last());

    [Test]
    public void Creating_a_client_is_listed_with_its_name()
    {
        var customer = NewCustomer();

        var entry = Last(customer);
        Assert.That(entry!.Action, Is.EqualTo(ActivityActions.Created));
        Assert.That(entry.SubjectTitle, Is.EqualTo("ТОВ «Агро»"));
        Assert.That(entry.SubjectId, Is.EqualTo(customer.PublicId.ToString()));
    }

    [Test]
    public void Revising_lists_the_changed_details()
    {
        var customer = NewCustomer();

        customer.Revise(ChangeAuthor.Staff(new UserId(1)), customer.Revision, "organization", "ТОВ «Агро-Плюс»", null, "12345678", true);

        Assert.That(Last(customer)!.Changes, Is.EqualTo(new[]
        {
            new ActivityChangeItem("Назва", "ТОВ «Агро»", "ТОВ «Агро-Плюс»"),
            new ActivityChangeItem("ЄДРПОУ / ІПН", null, "12345678"),
        }));
    }

    [Test]
    public void Adding_and_deleting_a_file_are_listed_with_the_file_name()
    {
        var customer = NewCustomer();
        var author = ChangeAuthor.Staff(new UserId(1));
        var file = customer.AddFile(author, "договір.pdf", "application/pdf", 10, "/k/a.pdf", DateTimeOffset.UtcNow).Value;
        var added = Last(customer);
        customer.RemoveFile(author, file.PublicId, DateTimeOffset.UtcNow);

        Assert.That((added!.Summary, Last(customer)!.Summary),
            Is.EqualTo(("Додано файл: договір.pdf", "Видалено файл: договір.pdf")));
    }
}
