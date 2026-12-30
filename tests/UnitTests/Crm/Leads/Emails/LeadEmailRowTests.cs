using Crm.Application.Features.Leads.Shared.Emails;
using Crm.Domain.Leads.Enums;

namespace UnitTests.Crm.Leads.Emails;

/// <summary>A lead as «Листування» sees it (MAIL-001 R-04).</summary>
public sealed class LeadEmailRowTests
{
    [Test]
    public void A_lead_is_open_until_it_is_a_client_or_closed()
    {
        var closed = Enum.GetValues<LeadStage>().Where(stage =>
            !new LeadEmailRow(1, "Лід", stage, null, null, null, null, null).Open);

        Assert.That(closed, Is.EquivalentTo(new[] { LeadStage.Client, LeadStage.Closed }));
    }

    [Test]
    public void Addresses_come_from_all_three_fields() =>
        Assert.That(new LeadEmailRow(1, "Лід", LeadStage.New, null, null, "a@x.ua", "b@x.ua", "c@x.ua").Emails,
            Is.EqualTo(new[] { "a@x.ua", "b@x.ua", "c@x.ua" }));
}
