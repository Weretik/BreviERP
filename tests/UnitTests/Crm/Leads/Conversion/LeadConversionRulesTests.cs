using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Conversion;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.Events;
using Crm.Domain.Leads.ValueObjects;

namespace UnitTests.Crm.Leads.Conversion;

/// <summary>LEAD-003 R-01, R-03, R-06, R-08: a lead becomes a client once and keeps its manager.</summary>
public sealed class LeadConversionRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
    private static readonly LeadPerson Vadym = new(new UserId(18), "Вадим");
    private static readonly LeadPerson Nastia = new(new UserId(17), "Настя");
    private static readonly LeadCustomer Client = new(new CustomerId(5), Guid.Parse("11111111-1111-1111-1111-111111111111"), "ТОВ Ромашка");
    private static readonly RequestKey Request = RequestKey.Create(Guid.Parse("22222222-2222-2222-2222-222222222222"), new string('a', 64));

    private static Lead NewLead(LeadPerson? owner) => Lead.CreateManual(
        new LeadManualDraft("Ромашка", "0501112233", null, null, null, null, null), new DateOnly(2026, 12, 1), Now, null, owner).Value;

    [Test]
    public void The_lead_keeps_its_manager_and_leaves_the_queue_with_a_link()
    {
        var lead = NewLead(Vadym);
        lead.RecordCall(Vadym, LeadCallResult.Create("Передзвонити", LeadOutcome.Callback, null, 10), "Чекає", Now.AddDays(1), Now);
        var version = lead.Version;

        Assert.That(lead.Convert(Client, null, Nastia, Request, Now).IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(lead.OwnerName, Is.EqualTo("Вадим"));
            Assert.That(lead.IsOpen, Is.False);
            Assert.That(lead.Stage, Is.EqualTo(LeadStage.Client));
            Assert.That(lead.NextContactAt, Is.Null);
            Assert.That(lead.Calls, Has.Count.EqualTo(1));
            Assert.That(lead.ConvertedCustomerPublicId, Is.EqualTo(Client.PublicId));
            Assert.That(lead.ConvertedByName, Is.EqualTo("Настя"));
            Assert.That(lead.Version, Is.EqualTo(version + 1));
            Assert.That(((IHasDomainEvents)lead).DomainEvents.OfType<LeadConverted>().Single().Customer, Is.EqualTo("ТОВ Ромашка"));
        });
    }

    [Test]
    public void A_free_lead_needs_a_manager()
    {
        var lead = NewLead(null);

        Assert.That(lead.Convert(Client, null, Nastia, Request, Now).Error!.Code, Is.EqualTo("Crm.Lead.Responsible.Required"));
        Assert.That(lead.IsConverted, Is.False);
        Assert.That(lead.Convert(Client, Vadym, Nastia, Request, Now).IsSuccess, Is.True);
        Assert.That(lead.OwnerName, Is.EqualTo("Вадим"));
    }

    [TestCase(LeadOutcome.Client)]
    [TestCase(LeadOutcome.Closed)]
    public void A_lead_closed_by_a_call_can_still_become_a_client(LeadOutcome outcome)
    {
        var lead = NewLead(Vadym);
        lead.RecordCall(Vadym, LeadCallResult.Create("Результат", outcome, null, 10), null, null, Now);

        Assert.That(lead.IsConverted, Is.False, "the old mark is only a call result (D-2)");
        Assert.That(lead.Convert(Client, null, Vadym, Request, Now).IsSuccess, Is.True);
    }

    [Test]
    public void A_client_is_neither_converted_again_nor_given_nor_freed()
    {
        var lead = NewLead(Vadym);
        lead.Convert(Client, null, Vadym, Request, Now);

        Assert.Multiple(() =>
        {
            Assert.That(lead.Convert(Client, null, Vadym, Request, Now).Error!.Message, Does.Contain("ТОВ Ромашка"));
            Assert.That(lead.AssignOwner(null, Vadym, true, Now).Error!.Code, Is.EqualTo("Crm.Lead.AlreadyClient"));
            Assert.That(lead.AssignOwner(Nastia, Vadym, true, Now).Error!.Code, Is.EqualTo("Crm.Lead.AlreadyClient"));
            Assert.That(lead.OwnerName, Is.EqualTo("Вадим"));
        });
    }
}
