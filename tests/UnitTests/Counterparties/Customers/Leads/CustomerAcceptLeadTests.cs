using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Leads;
using Counterparties.Domain.Customers.Profile;

namespace UnitTests.Counterparties.Customers.Leads;

/// <summary>LEAD-003 R-03, R-05…R-07: what a client card takes from a lead.</summary>
public sealed class CustomerAcceptLeadTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
    private static readonly ChangeAuthor Author = ChangeAuthor.Staff(new UserId(7));
    private static readonly CustomerResponsible Vadym = CustomerResponsible.Create(new UserId(7), "Вадим").Value;

    private static Customer Card(CustomerResponsible? responsible = null) =>
        Customer.Create("organization", "ТОВ Ромашка", null, null, new UserId(3), responsible: responsible).Value;

    private static CustomerChannel Phone(string value) => CustomerChannel.Create("phone", value).Value;
    private static CustomerChannel Email(string value) => CustomerChannel.Create("email", value).Value;

    private static DomainResult Accept(Customer card, params CustomerChannel[] channels) =>
        card.AcceptLead(Author, LeadOrigin.Create(41, 900).Value, "Ромашка", "Олена", channels, Vadym, Now);

    [Test]
    public void An_empty_card_gets_the_contact_the_responsible_the_identities_and_a_history_line()
    {
        var card = Card();

        Assert.That(Accept(card, Phone("+380501112233"), Email("info@romashka.ua")).IsSuccess, Is.True);

        var contact = card.Contacts.Single();
        Assert.That(contact.IsPrimary, Is.True);
        Assert.That(contact.Name, Is.EqualTo("Олена"));
        Assert.That(contact.Channels.Count, Is.EqualTo(2));
        Assert.That(card.ResponsibleName, Is.EqualTo("Вадим"));
        Assert.That(card.ExternalIdentities.Select(x => (x.Source, x.ExternalId)), Is.EqualTo([("brevi", "41"), ("keepincrm", "900")]));
        Assert.That(card.ExternalIdentities.Select(x => x.Type), Is.All.EqualTo("lead"));
        Assert.That(card.RecordedChanges.Single(x => x.Action == CustomerChangeActions.LeadAccepted).Subject, Is.EqualTo("Ромашка"));
    }

    [Test]
    public void A_responsible_already_on_the_card_stays()
    {
        var nastia = CustomerResponsible.Create(new UserId(9), "Настя").Value;
        var card = Card(nastia);
        Assert.That(Accept(card).IsSuccess, Is.True);
        Assert.That(card.Responsible, Is.EqualTo(nastia));

        var named = Card(CustomerResponsible.Create(null, "Колишній менеджер").Value);
        Assert.That(Accept(named).IsSuccess, Is.True);
        Assert.That(named.ResponsibleName, Is.EqualTo("Колишній менеджер"));
    }

    [Test]
    public void Only_missing_phones_and_emails_are_added_and_the_primary_contact_stays()
    {
        var card = Card();
        Assert.That(card.SaveContact(Author, card.Revision, null, "Ірина", null, true, true,
            [Phone("050 111 22 33, 067 000 11 22"), Email("INFO@romashka.ua")]).IsSuccess, Is.True);

        Assert.That(Accept(card, Phone("+380501112233"), Phone("+380670001122"), Phone("+380991234567"), Email("info@romashka.ua")).IsSuccess, Is.True);

        Assert.That(card.Contacts.Count, Is.EqualTo(2));
        Assert.That(card.Contacts.Single(x => x.IsPrimary).Name, Is.EqualTo("Ірина"));
        Assert.That(card.Contacts.Single(x => !x.IsPrimary).Channels.Single().Value, Is.EqualTo("+380991234567"));
    }

    [Test]
    public void Nothing_missing_adds_no_contact()
    {
        var card = Card();
        Assert.That(Accept(card).IsSuccess, Is.True);
        Assert.That(card.Contacts, Is.Empty);
    }

    [Test]
    public void A_card_not_in_use_takes_no_lead()
    {
        var card = Card();
        Assert.That(card.Revise(Author, card.Revision, card.Kind, card.DisplayName, null, null, false).IsSuccess, Is.True);

        Assert.That(Accept(card).Error!.Code, Is.EqualTo("crm.customer_lead_card_inactive"));
        Assert.That(card.ExternalIdentities, Is.Empty);
    }

    [TestCase(0, null)]
    [TestCase(1, 0L)]
    public void A_lead_needs_real_ids(long leadId, long? keepinId) => Assert.That(LeadOrigin.Create(leadId, keepinId).IsFailure, Is.True);
}
