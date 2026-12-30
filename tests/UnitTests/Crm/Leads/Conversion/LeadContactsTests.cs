using Crm.Domain.Leads;
using Crm.Domain.Leads.Conversion;
using Crm.Domain.Leads.ValueObjects;

namespace UnitTests.Crm.Leads.Conversion;

/// <summary>LEAD-003 R-05: phones and e-mails found in the free text of a lead.</summary>
public sealed class LeadContactsTests
{
    private static LeadContacts Of(string contacts, string? email = null, string? whom = null) => LeadContacts.Of(
        Lead.CreateManual(new LeadManualDraft("Ромашка", contacts, email, null, null, whom, null),
            new DateOnly(2026, 12, 1), DateTimeOffset.UnixEpoch, null, null).Value);

    [TestCase("+380 93 405 94 66", new[] { "+380934059466" })]
    [TestCase("(050) 111-22-33; 067 000 11 22", new[] { "+380501112233", "+380670001122" })]
    [TestCase("050 111 22 33 067 000 11 22", new[] { "+380501112233", "+380670001122" })]
    [TestCase("0501112233, +38 050 111 22 33", new[] { "+380501112233" })]
    [TestCase("тел. 38(044)2001122 офіс", new[] { "+380442001122" })]
    [TestCase("+48 22 123 45 67", new[] { "+48221234567" })]
    [TestCase("дзвонити 01.02.2026 10:00, код 12345678", new string[0])]
    public void Phones(string text, string[] expected) => Assert.That(Of(text).Phones, Is.EqualTo(expected));

    [Test]
    public void Emails_come_from_both_fields_once()
    {
        var found = Of("0501112233, Sales@site.ua.", "sales@site.ua", "Олена olena@site.ua");
        Assert.That(found.Emails, Is.EqualTo(new[] { "Sales@site.ua", "olena@site.ua" }));
        Assert.That(found.Phones, Is.EqualTo(new[] { "+380501112233" }));
    }

    [Test]
    public void A_contact_of_a_card_keeps_ten_at_most()
    {
        var phones = string.Join(", ", Enumerable.Range(10, 12).Select(x => $"05011122{x}"));
        var found = Of(phones, "a@site.ua");
        Assert.That(found.Phones.Count + found.Emails.Count, Is.EqualTo(LeadContacts.MaxCount));
    }
}
