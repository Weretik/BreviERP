using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.ExternalIdentities;

namespace UnitTests.Counterparties.Customers;

[TestFixture]
public sealed class CustomerRulesTests
{
    [Test]
    public void SelectingPrimaryContactDemotesPreviousPrimary()
    {
        var customer = NewCustomer();
        customer.SaveContact(ChangeAuthor.Staff(new UserId(1)), 1, null, "First", null, true, true, []);
        var selected = customer.SaveContact(ChangeAuthor.Staff(new UserId(1)), 2, null, "Second", null, true, true, []).Value;
        Assert.That(customer.Contacts.Count(x => x.Active && x.IsPrimary), Is.EqualTo(1));
        Assert.That(selected.IsPrimary, Is.True);
    }

    [Test]
    public void DeactivatingContactClearsPrimaryAndRejectsStaleRevision()
    {
        var customer = NewCustomer();
        var contact = customer.SaveContact(ChangeAuthor.Staff(new UserId(1)), 1, null, "First", null, true, true, []).Value;
        customer.SaveContact(ChangeAuthor.Staff(new UserId(1)), 2, contact.PublicId, "First", null, false, true, []);
        Assert.That(contact.IsPrimary, Is.False);
        Assert.That(customer.Revise(ChangeAuthor.Staff(new UserId(1)), 2, "person", "Changed", null, null, true).Error?.Code, Is.EqualTo("crm.customer_stale"));
    }

    [TestCase("email", "not-mail")]
    [TestCase("phone", "abc")]
    public void InvalidChannelIsRejected(string kind, string value)
    {
        Assert.That(CustomerChannel.Create(kind, value).IsFailure, Is.True);
    }

    [Test]
    public void InternationalPhoneRetainsDisplayAndNormalizesDigits()
    {
        var channel = CustomerChannel.Create("phone", "+44 (20) 1234-5678").Value;
        Assert.That(channel.Value, Is.EqualTo("+44 (20) 1234-5678"));
        Assert.That(channel.NormalizedValue, Is.EqualTo("442012345678"));
    }

    [Test]
    public void SimilarNamesAreIndependentCustomersAndMergePreservesContactIdentity()
    {
        var survivor = NewCustomer();
        var victim = NewCustomer();
        var contact = victim.SaveContact(ChangeAuthor.Staff(new UserId(1)), 1, null, "Original", null, true, true, []).Value;
        Assert.That(survivor.MergeFrom(ChangeAuthor.Staff(new UserId(1)), victim, 1, 2).IsSuccess, Is.True);
        Assert.That(survivor.Contacts.Single().PublicId, Is.EqualTo(contact.PublicId));
        Assert.That(victim.Active, Is.False);
        Assert.That(victim.Contacts, Is.Empty);
    }

    [Test]
    public void SameSourceDifferentExternalIdsSurviveAProvenDuplicateMerge()
    {
        var survivor = NewCustomer();
        var victim = NewCustomer();
        survivor.AddExternalIdentity(CustomerExternalIdentity.Create("fixture", "client", "client-1").Value);
        victim.AddExternalIdentity(CustomerExternalIdentity.Create("fixture", "client", "client-2").Value);
        Assert.That(survivor.MergeFrom(ChangeAuthor.Staff(new UserId(1)), victim, 1, 1).IsSuccess, Is.True);
        Assert.That(survivor.ExternalIdentities.Select(x => x.ExternalId), Is.EquivalentTo(new[] { "client-1", "client-2" }));
    }

    private static Customer NewCustomer() => Customer.Create("person", "Synthetic customer", null, null, new UserId(1)).Value;
}
