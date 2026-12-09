using Crm.Application.Features.Leads.Commands.AssignLeadOwner;
using Crm.Application.Features.Leads.Commands.CreateLead;
using Crm.Application.Features.Leads.Commands.SyncLeads;
using Crm.Application.Features.Leads.Queries.GetLeads;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;

namespace UnitTests.Crm.Leads;

/// <summary>Inputs of «Додати лід», the owner, the sync and the source filter (LEAD-001 R-13…R-16), in Ukrainian.</summary>
public sealed class LeadValidatorTests
{
    private static readonly LeadActor Actor = new(17, false);

    private static CreateLeadInput Input(string company = "ТОВ Сокіл", string phone = "+380501112233") =>
        new(Guid.NewGuid(), company, phone, null, null, null, null, null, false);

    [Test]
    public void A_manual_lead_needs_a_company_and_a_phone()
    {
        var validator = new CreateLeadValidator();

        Assert.Multiple(() =>
        {
            Assert.That(validator.Validate(new CreateLeadCommand(Actor, Input())).IsValid, Is.True);
            Assert.That(validator.Validate(new CreateLeadCommand(Actor, Input(company: ""))).Errors.Single().ErrorMessage,
                Is.EqualTo("Вкажіть назву підприємства."));
            Assert.That(validator.Validate(new CreateLeadCommand(Actor, Input(phone: ""))).Errors.Single().ErrorMessage,
                Is.EqualTo("Вкажіть телефон."));
            Assert.That(validator.Validate(new CreateLeadCommand(Actor, Input() with { RequestId = Guid.Empty })).IsValid,
                Is.False);
        });
    }

    [Test]
    public void The_owner_needs_the_loaded_version_and_a_real_user_or_null()
    {
        var validator = new AssignLeadOwnerValidator();

        Assert.Multiple(() =>
        {
            Assert.That(validator.Validate(new AssignLeadOwnerCommand(Actor, 1, new AssignLeadOwnerInput(null, 3))).IsValid, Is.True);
            Assert.That(validator.Validate(new AssignLeadOwnerCommand(Actor, 1, new AssignLeadOwnerInput(18, 3))).IsValid, Is.True);
            Assert.That(validator.Validate(new AssignLeadOwnerCommand(Actor, 1, new AssignLeadOwnerInput(0, 3))).IsValid, Is.False);
            Assert.That(validator.Validate(new AssignLeadOwnerCommand(Actor, 1, new AssignLeadOwnerInput(18, 0))).IsValid, Is.False);
        });
    }

    [Test]
    public void The_sync_runs_at_least_one_source_and_the_list_knows_the_sources()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new SyncLeadsValidator().Validate(new SyncLeadsCommand()).IsValid, Is.True);
            Assert.That(new SyncLeadsValidator().Validate(new SyncLeadsCommand(Sheet: false, Keepin: false)).IsValid, Is.False);
            Assert.That(new GetLeadsValidator().Validate(new GetLeadsQuery(Actor, null, null, null, null, 1, 25, "KeepinCrm")).IsValid,
                Is.True);
            Assert.That(new GetLeadsValidator().Validate(new GetLeadsQuery(Actor, null, null, null, null, 1, 25, "Excel"))
                .Errors.Single().ErrorMessage, Is.EqualTo("Невідоме джерело ліда: очікується Sheet, KeepinCrm або Manual."));
        });
    }
}
