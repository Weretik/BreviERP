using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.ValueObjects;

namespace UnitTests.Crm.Leads;

/// <summary>Who may set the manager of a lead (LEAD-001 R-14): the rule lives in the root.</summary>
public sealed class LeadOwnerRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private static readonly LeadPerson Anastasia = new(new UserId(17), "Анастасія");
    private static readonly LeadPerson Vadym = new(new UserId(18), "Вадим");
    private static readonly LeadPerson Director = new(new UserId(1), "Директор");

    private static Lead FreeLead() =>
        Lead.CreateManual(new LeadManualDraft("ТОВ Ромашка", "+380671234567", null, null, null, null, null),
            new DateOnly(2026, 12, 9), Now).Value;

    private static Lead LeadOf(LeadPerson owner)
    {
        var lead = FreeLead();
        lead.Take(owner, Now);
        return lead;
    }

    [Test]
    public void A_manager_takes_only_a_free_lead_for_himself()
    {
        var lead = FreeLead();

        Assert.That(lead.AssignOwner(Anastasia, Vadym, byAdmin: false, Now).Error?.Code, Is.EqualTo("Crm.Lead.OnlyForSelf"));
        Assert.That(lead.AssignOwner(Vadym, Vadym, byAdmin: false, Now).IsSuccess, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(lead.OwnerUserId, Is.EqualTo(Vadym.UserId));
            Assert.That(lead.Stage, Is.EqualTo(LeadStage.InWork));
            Assert.That(lead.AssignOwner(Vadym, Vadym, byAdmin: false, Now).IsSuccess, Is.True, "again: nothing changes");
        });
    }

    [Test]
    public void A_manager_cannot_take_or_free_somebody_elses_lead()
    {
        var lead = LeadOf(Anastasia);

        var taken = lead.AssignOwner(Vadym, Vadym, byAdmin: false, Now);
        var freed = lead.AssignOwner(null, Vadym, byAdmin: false, Now);

        Assert.Multiple(() =>
        {
            Assert.That(taken.Error?.Code, Is.EqualTo("Crm.Lead.Taken"));
            Assert.That(taken.Error?.Message, Is.EqualTo("Цей лід уже взяв(ла) Анастасія."));
            Assert.That(freed.Error?.Code, Is.EqualTo("Crm.Lead.ReleaseForbidden"));
            Assert.That(lead.OwnerUserId, Is.EqualTo(Anastasia.UserId));
        });
    }

    [Test]
    public void A_manager_gives_back_his_own_lead()
    {
        var lead = LeadOf(Vadym);

        Assert.That(lead.AssignOwner(null, Vadym, byAdmin: false, Now).IsSuccess, Is.True);
        Assert.That((lead.OwnerUserId, lead.Stage), Is.EqualTo(((UserId?)null, LeadStage.New)));
    }

    [Test]
    public void Admin_gives_any_lead_to_anybody_and_frees_it()
    {
        var lead = LeadOf(Anastasia);
        var version = lead.Version;

        Assert.That(lead.AssignOwner(Vadym, Director, byAdmin: true, Now).IsSuccess, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That((lead.OwnerUserId, lead.OwnerName), Is.EqualTo(((UserId?)Vadym.UserId, "Вадим")));
            Assert.That(lead.Version, Is.EqualTo(version + 1));
        });

        Assert.That(lead.AssignOwner(null, Director, byAdmin: true, Now).IsSuccess, Is.True);
        Assert.That(lead.OwnerUserId, Is.Null);
    }

    [Test]
    public void A_finished_lead_gets_no_new_owner()
    {
        var lead = LeadOf(Anastasia);
        lead.RecordCall(Anastasia, LeadCallResult.Create("Відмова", LeadOutcome.Closed, null, 1), null, null, Now);

        Assert.That(lead.AssignOwner(Vadym, Director, byAdmin: true, Now).Error?.Code, Is.EqualTo("Crm.Lead.Closed"));
    }

    [Test]
    public void A_call_keeps_the_last_comment_and_outcome()
    {
        var lead = LeadOf(Anastasia);
        lead.RecordCall(Anastasia, LeadCallResult.Create("Передзвонити", LeadOutcome.Callback, null, 1), "Після обіду",
            Now.AddDays(1), Now);
        lead.RecordCall(Anastasia, LeadCallResult.Create("Не дозвонились", LeadOutcome.Retry, 1, 2), null, null, Now);

        Assert.Multiple(() =>
        {
            Assert.That(lead.LastComment, Is.EqualTo("Після обіду"), "a call without a comment keeps the last one");
            Assert.That(lead.LastOutcome, Is.EqualTo(LeadOutcome.Retry));
            Assert.That(lead.LastResultName, Is.EqualTo("Не дозвонились"));
        });
    }
}
