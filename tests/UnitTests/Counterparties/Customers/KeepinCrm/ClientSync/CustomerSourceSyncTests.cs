using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Sources;

namespace UnitTests.Counterparties.Customers.KeepinCrm.ClientSync;

/// <summary>The root's rules for data that comes from KeepinCRM (CP-002 R-01–R-05).</summary>
[TestFixture]
public sealed class CustomerSourceSyncTests
{
    private static readonly ChangeAuthor Manager = ChangeAuthor.Staff(new UserId(7));
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private const string MainKey = "keepincrm:10:client";

    private static Customer NewCustomer() =>
        Customer.Create("organization", "ТОВ «Агро»", null, null, new UserId(1), ChangeAuthor.KeepinCrm).Value;

    private static CustomerChannel Phone(string value) => CustomerChannel.Create("phone", value).Value;

    [Test]
    public void The_original_creation_date_replaces_a_later_one_but_not_a_future_or_later_one()
    {
        var customer = NewCustomer();
        var revision = customer.Revision;
        var original = new DateTimeOffset(2021, 3, 4, 10, 0, 0, TimeSpan.Zero);

        Assert.Multiple(() =>
        {
            Assert.That(customer.KeepOriginalCreation(original, Now), Is.True);
            Assert.That(customer.CreatedAt, Is.EqualTo(original));
            Assert.That(customer.KeepOriginalCreation(original.AddDays(5), Now), Is.False);
            Assert.That(customer.KeepOriginalCreation(Now.AddDays(3), Now), Is.False);
            Assert.That(customer.CreatedAt, Is.EqualTo(original));
            Assert.That(customer.Revision, Is.EqualTo(revision));
            Assert.That(customer.RecordedChanges, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void Details_follow_KeepinCRM_until_somebody_changes_them_in_Brevi()
    {
        var customer = NewCustomer();
        Assert.That(customer.SyncDetails("organization", "ТОВ «Агро-2»", true).Value, Is.EqualTo(SourceSyncOutcome.Changed));
        Assert.That(customer.RecordedChanges.Last().AuthorUserId, Is.Null);

        customer.Revise(Manager, customer.Revision, "organization", "ТОВ «Агро» (Brevi)", null, null, true);
        var outcome = customer.SyncDetails("organization", "ТОВ «Агро-3»", true).Value;

        Assert.That((outcome, customer.DisplayName), Is.EqualTo((SourceSyncOutcome.KeptBreviEdit, "ТОВ «Агро» (Brevi)")));
    }

    [Test]
    public void The_same_details_again_are_unchanged()
    {
        var customer = NewCustomer();
        customer.SyncDetails("organization", "ТОВ «Агро»", true);
        var revision = customer.Revision;

        Assert.That(customer.SyncDetails("organization", "ТОВ «Агро»", true).Value, Is.EqualTo(SourceSyncOutcome.Unchanged));
        Assert.That(customer.Revision, Is.EqualTo(revision));
    }

    [Test]
    public void A_source_contact_is_added_updated_kept_after_a_Brevi_edit_and_retired_when_gone()
    {
        var customer = NewCustomer();
        Assert.That(customer.SyncContact(MainKey, "Олена", null, [Phone("0671234567")], true).Value,
            Is.EqualTo(SourceSyncOutcome.Changed));
        var contact = customer.Contacts.Single();
        Assert.That((contact.SourceKey, contact.IsPrimary), Is.EqualTo((MainKey, true)));

        Assert.That(customer.SyncContact(MainKey, "Олена", null, [Phone("0671234567")], true).Value,
            Is.EqualTo(SourceSyncOutcome.Unchanged));
        Assert.That(customer.SyncContact(MainKey, "Олена", "Директор", [Phone("0671234567")], true).Value,
            Is.EqualTo(SourceSyncOutcome.Changed));

        customer.SaveContact(Manager, customer.Revision, contact.PublicId, "Олена", "Директор", true, true, [Phone("0500000000")]);
        Assert.That(customer.SyncContact(MainKey, "Олена", "Директор", [Phone("0671234567")], true).Value,
            Is.EqualTo(SourceSyncOutcome.KeptBreviEdit));
        Assert.That(contact.Channels.Single().NormalizedValue, Is.EqualTo("0500000000"));

        customer.SyncContact("keepincrm:10:contact:5", "Іван", null, [Phone("0631112233")], false);
        var retired = customer.RetireSourceContacts("keepincrm:10:", new HashSet<string> { MainKey });

        Assert.Multiple(() =>
        {
            Assert.That(retired, Is.EqualTo(new[] { SourceSyncOutcome.Changed }));
            Assert.That(customer.Contacts.Single(x => x.Name == "Іван").Active, Is.False);
            Assert.That(contact.Active, Is.True);
        });
    }

    [Test]
    public void A_source_note_is_added_once_and_follows_a_changed_text()
    {
        var customer = NewCustomer();
        var written = new DateTimeOffset(2022, 1, 1, 9, 0, 0, TimeSpan.Zero);

        Assert.Multiple(() =>
        {
            Assert.That(customer.KeepSourceNote("keepincrm:10:comment", "Любить синій", written, "Марія").Value, Is.True);
            Assert.That(customer.KeepSourceNote("keepincrm:10:comment", "Любить синій", written, "Марія").Value, Is.False);
            Assert.That(customer.KeepSourceNote("keepincrm:10:comment", "Любить зелений", written, "Марія").Value, Is.True);
            var note = customer.Notes.Single();
            Assert.That((note.Text, note.WrittenAt, note.AuthorName), Is.EqualTo(("Любить зелений", (DateTimeOffset?)written, "Марія")));
        });
    }
}
