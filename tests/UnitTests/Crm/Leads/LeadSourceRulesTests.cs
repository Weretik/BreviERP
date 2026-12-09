using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Features.Leads.Shared.Sync;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.ValueObjects;

namespace UnitTests.Crm.Leads;

/// <summary>Leads from the sheet, KeepinCRM and the admin (LEAD-001 R-12, R-13, R-15, R-16).</summary>
public sealed class LeadSourceRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 9);
    private static readonly LeadPerson Anastasia = new(new UserId(17), "Анастасія");

    private static readonly string?[] Header =
        ["ID", "Кто взял в работу", "Предприятие", "Регион", "Открытый контакт", "Результат звонка", "Следующий контакт", "Комментарий"];

    private static LeadSheetRow Row(string company, string? owner = null, string? result = null, string? phone = "+380 93 405 94 66") =>
        LeadSheetParser.Parse([Header, ["5", owner, company, "Київ", phone, result, "10.12.2026", "Просили КП"]]).Value.Rows[0];

    private static LeadManualDraft Draft(string? company = "ТОВ \"Сокіл\"", string? phone = "+380501112233") =>
        new(company, phone, "info@sokil.ua", null, "Склад", "Олена", "Знайшов на виставці");

    [Test]
    public void The_sheet_manager_columns_never_take_a_lead_or_record_a_call()
    {
        var lead = Lead.Create(Row("L&S", "Анастасия", "Отказ"), Now);

        Assert.Multiple(() =>
        {
            Assert.That(lead.Source, Is.EqualTo(LeadSource.Sheet));
            Assert.That(lead.OwnerUserId, Is.Null);
            Assert.That(lead.CallCount, Is.EqualTo(0));
            Assert.That(lead.Stage, Is.EqualTo(LeadStage.New));
            Assert.That(lead.SheetNotes, Is.EqualTo(
                "Хто взяв: Анастасия\nРезультат дзвінка: Отказ\nНаступний контакт: 10.12.2026\nКоментар: Просили КП"));
        });
    }

    [Test]
    public void A_manual_lead_needs_a_company_and_a_phone()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Lead.CreateManual(Draft(company: " «» "), Today, Now).Error?.Code, Is.EqualTo("Crm.Lead.Company.Required"));
            Assert.That(Lead.CreateManual(Draft(phone: " "), Today, Now).Error?.Code, Is.EqualTo("Crm.Lead.Phone.Required"));
        });
    }

    [Test]
    public void A_manual_lead_keeps_what_the_manager_wrote_and_may_be_taken_at_once()
    {
        var lead = Lead.CreateManual(Draft(), Today, Now, takenBy: Anastasia).Value;

        Assert.Multiple(() =>
        {
            Assert.That(lead.Source, Is.EqualTo(LeadSource.Manual));
            Assert.That(lead.SourceId, Is.Null);
            Assert.That(lead.InSheet, Is.False);
            Assert.That(lead.NameKey, Is.EqualTo(Lead.KeyOf("тов сокіл")));
            Assert.That((lead.Contacts, lead.Email, lead.Industry, lead.WhomToCall, lead.Note),
                Is.EqualTo(("+380501112233", "info@sokil.ua", "Склад", "Олена", "Знайшов на виставці")));
            Assert.That(lead.AddedOn, Is.EqualTo(Today));
            Assert.That((lead.OwnerUserId, lead.Stage), Is.EqualTo(((UserId?)Anastasia.UserId, LeadStage.InWork)));
        });
    }

    [Test]
    public void A_sheet_row_fills_only_the_empty_fields_of_a_manual_lead()
    {
        var lead = Lead.CreateManual(Draft(), Today, Now).Value;

        var changed = lead.ApplySheet(Row("ТОВ Сокіл", phone: "+380 44 000 00 00"), Now);

        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.True);
            Assert.That(lead.Source, Is.EqualTo(LeadSource.Manual));
            Assert.That(lead.SourceId, Is.EqualTo(5));
            Assert.That(lead.InSheet, Is.True);
            Assert.That(lead.Company, Is.EqualTo("ТОВ \"Сокіл\""), "the manager's name stays");
            Assert.That(lead.Contacts, Is.EqualTo("+380501112233"), "the manager's phone stays");
            Assert.That(lead.Region, Is.EqualTo("Київ"), "an empty field is filled");
        });
    }

    [Test]
    public void A_keepin_lead_is_created_refreshed_and_never_changes_the_calling_work()
    {
        var card = new LeadKeepinCard(501, "ТОВ Вектор", "Ігор", "+380671234567, 0501112233", "a@vector.ua", "Львів", "З виставки");
        var lead = Lead.CreateFromKeepin(card, Today, Now).Value;
        lead.Take(Anastasia, Now);

        var same = lead.ApplyKeepin(card, Now);
        var changed = lead.ApplyKeepin(card with { Name = "ТОВ Вектор Плюс", Phones = "+380671234567" }, Now);

        Assert.Multiple(() =>
        {
            Assert.That(lead.Source, Is.EqualTo(LeadSource.KeepinCrm));
            Assert.That(lead.KeepinCrmClientId, Is.EqualTo(501));
            Assert.That((same, changed), Is.EqualTo((false, true)));
            Assert.That((lead.Company, lead.Contacts, lead.WhomToCall, lead.Email, lead.Region, lead.Note),
                Is.EqualTo(("ТОВ Вектор Плюс", "+380671234567", "Ігор", "a@vector.ua", "Львів", "З виставки")));
            Assert.That(lead.OwnerUserId, Is.EqualTo(Anastasia.UserId));
        });
    }

    [Test]
    public void A_keepin_lead_links_a_sheet_lead_and_fills_only_its_empty_fields()
    {
        var lead = Lead.Create(Row("ТОВ Вектор"), Now);

        lead.ApplyKeepin(new LeadKeepinCard(501, "тов вектор", "Ігор", "+380671234567", "a@vector.ua", "Одеса", null), Now);

        Assert.Multiple(() =>
        {
            Assert.That(lead.Source, Is.EqualTo(LeadSource.Sheet));
            Assert.That(lead.KeepinCrmClientId, Is.EqualTo(501));
            Assert.That((lead.Company, lead.Region, lead.Contacts), Is.EqualTo(("ТОВ Вектор", "Київ", "+380 93 405 94 66")));
            Assert.That((lead.Email, lead.WhomToCall), Is.EqualTo(("a@vector.ua", "Ігор")));
        });
    }

    [Test]
    public void A_keepin_card_without_a_name_is_refused()
    {
        Assert.That(Lead.CreateFromKeepin(new LeadKeepinCard(7, null, null, "+380", null, null, null), Today, Now).IsFailure,
            Is.True);
    }
}
