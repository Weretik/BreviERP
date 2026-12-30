using Crm.Application.Features.Leads.Shared.Emails;

namespace UnitTests.Crm.Leads.Emails;

/// <summary>E-mails inside the free texts of a lead (MAIL-001 R-04).</summary>
public sealed class LeadEmailsTests
{
    [Test]
    public void Every_address_of_every_text_is_found_once_in_lower_case() =>
        Assert.That(LeadEmails.Of("Info@Lead.ua; sales@lead.ua", null, "Олена (buh.o-k@lead.com.ua), 050 111 22 33, INFO@lead.ua."),
            Is.EqualTo(new[] { "info@lead.ua", "sales@lead.ua", "buh.o-k@lead.com.ua" }));

    [TestCase(null)]
    [TestCase("немає пошти")]
    [TestCase("@telegram, name@host")]
    public void A_text_without_an_address_gives_none(string? text) => Assert.That(LeadEmails.Of(text), Is.Empty);
}
