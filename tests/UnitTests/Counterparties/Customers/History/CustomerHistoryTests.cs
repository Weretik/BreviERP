using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.History;

namespace UnitTests.Counterparties.Customers.History;

/// <summary>Every change of a client card writes one history line: when, who, what (CP-002 R-06, SC-05).</summary>
[TestFixture]
public sealed class CustomerHistoryTests
{
    private static readonly ChangeAuthor Manager = ChangeAuthor.Staff(new UserId(7));

    private static Customer NewCustomer() =>
        Customer.Create("organization", "ТОВ «Агро»", null, null, new UserId(1)).Value;

    private static CustomerChannel Phone(string value) => CustomerChannel.Create("phone", value).Value;

    [Test]
    public void Creating_a_client_writes_a_created_line_by_its_owner()
    {
        var customer = NewCustomer();

        var line = customer.RecordedChanges.Single();
        Assert.That((line.Action, line.AuthorUserId, line.Changes.Count),
            Is.EqualTo((CustomerChangeActions.Created, (int?)1, 0)));
    }

    [Test]
    public void A_client_created_by_the_KeepinCRM_sync_is_imported_without_a_staff_author()
    {
        var customer = Customer.Create("person", "Петро", null, null, new UserId(1), ChangeAuthor.KeepinCrm).Value;

        var line = customer.RecordedChanges.Single();
        Assert.That((line.Action, line.AuthorUserId), Is.EqualTo((CustomerChangeActions.Imported, (int?)null)));
    }

    [Test]
    public void Revising_writes_the_changed_fields_with_before_and_after_and_the_author()
    {
        var customer = NewCustomer();

        customer.Revise(Manager, customer.Revision, "organization", "ТОВ «Агро-Плюс»", null, "12345678", true);

        var line = customer.RecordedChanges.Last();
        Assert.Multiple(() =>
        {
            Assert.That((line.Action, line.AuthorUserId), Is.EqualTo((CustomerChangeActions.Changed, (int?)7)));
            Assert.That(line.Changes, Is.EqualTo(new[]
            {
                new CustomerFieldChange("Назва", "ТОВ «Агро»", "ТОВ «Агро-Плюс»"),
                new CustomerFieldChange("ЄДРПОУ / ІПН", null, "12345678"),
            }));
        });
    }

    [Test]
    public void Saving_the_same_details_writes_no_line()
    {
        var customer = NewCustomer();

        customer.Revise(Manager, customer.Revision, "organization", "ТОВ «Агро»", null, null, true);

        Assert.That(customer.RecordedChanges, Has.Count.EqualTo(1));
    }

    [Test]
    public void Adding_and_changing_a_contact_write_its_fields()
    {
        var customer = NewCustomer();
        var contact = customer.SaveContact(Manager, customer.Revision, null, "Олена", "Бухгалтер", true, true,
            [Phone("0671234567")]).Value;

        customer.SaveContact(Manager, customer.Revision, contact.PublicId, "Олена", "Директор", true, true,
            [Phone("0671234567"), Phone("0509998877")]);

        var added = customer.RecordedChanges.ElementAt(1);
        var changed = customer.RecordedChanges.ElementAt(2);
        Assert.Multiple(() =>
        {
            Assert.That((added.Action, added.Subject), Is.EqualTo((CustomerChangeActions.ContactAdded, "Олена")));
            Assert.That(added.Changes, Does.Contain(new CustomerFieldChange("Телефони", null, "0671234567")));
            Assert.That((changed.Action, changed.Subject), Is.EqualTo((CustomerChangeActions.ContactChanged, "Олена")));
            Assert.That(changed.Changes, Is.EqualTo(new[]
            {
                new CustomerFieldChange("Посада", "Бухгалтер", "Директор"),
                new CustomerFieldChange("Телефони", "0671234567", "0671234567, 0509998877"),
            }));
        });
    }

    [Test]
    public void Merging_writes_a_line_on_both_clients()
    {
        var survivor = NewCustomer();
        var victim = Customer.Create("organization", "ФОП Дубль", null, null, new UserId(1)).Value;

        survivor.MergeFrom(Manager, victim, survivor.Revision, victim.Revision);

        Assert.Multiple(() =>
        {
            Assert.That((survivor.RecordedChanges.Last().Action, survivor.RecordedChanges.Last().Subject),
                Is.EqualTo((CustomerChangeActions.Merged, "ФОП Дубль")));
            Assert.That((victim.RecordedChanges.Last().Action, victim.RecordedChanges.Last().Subject),
                Is.EqualTo((CustomerChangeActions.MergedInto, "ТОВ «Агро»")));
        });
    }
}
