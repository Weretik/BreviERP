using BuildingBlocks.Domain.Identifiers.People;
using ActivityLog.Contracts.Activity;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Events;
using Crm.Application.Features.Activity.EventHandlers;
using Crm.Application.Features.Leads.Shared.Sync;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Conversion;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.ValueObjects;

namespace UnitTests.Crm.Activity;

/// <summary>Lead actions of a person read as «Журнал дій» entries; the sheet sync is not listed (ACT-001).</summary>
public sealed class LeadActivityTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 16, 8, 0, 0, TimeSpan.Zero);
    private static readonly LeadPerson Anastasia = new(new UserId(17), "Анастасія");
    private readonly LeadActivity _describer = new();

    private static readonly string?[] Header =
    [
        "ID", "Кто взял в работу", "Предприятие", "Результат звонка",
    ];

    private static Lead NewLead() =>
        Lead.Create(LeadSheetParser.Parse([Header, ["1", null, "L&S Distributions", null]]).Value.Rows[0], Now);

    private static IReadOnlyCollection<IDomainEvent> Events(IHasDomainEvents source) => source.DomainEvents;

    [Test]
    public void Taking_and_releasing_are_listed()
    {
        var lead = NewLead();

        lead.Take(Anastasia, Now);
        lead.Release(Now);

        var entries = Events(lead).Select(_describer.Describe).ToList();
        Assert.That(entries.Select(x => x!.Summary), Is.EqualTo(new[]
        {
            "Взято в роботу",
            "Повернуто у вільні (був у Анастасія)",
        }));
        Assert.That(entries[0]!.SubjectTitle, Is.EqualTo("L&S Distributions"));
    }

    [Test]
    public void A_recorded_call_names_the_result()
    {
        var lead = NewLead();
        lead.Take(Anastasia, Now);
        ((IHasDomainEvents)lead).ClearDomainEvents();

        lead.RecordCall(Anastasia, LeadCallResult.Create("Не взяли", LeadOutcome.Retry, 1, 1), " Перезвонити ", null, Now);

        Assert.That(_describer.Describe(Events(lead).Single())!.Summary, Is.EqualTo("Дзвінок: Не взяли; Перезвонити"));
    }

    [Test]
    public void A_conversion_names_the_client()
    {
        var lead = NewLead();

        lead.Convert(new LeadCustomer(new CustomerId(5), Guid.NewGuid(), "ТОВ Ромашка"), Anastasia, Anastasia,
            RequestKey.Create(Guid.NewGuid(), new string('a', 64)), Now);

        Assert.That(_describer.Describe(Events(lead).Single())!.Summary, Is.EqualTo("Перетворено на клієнта «ТОВ Ромашка»"));
    }

    [Test]
    public void The_sheet_sync_raises_nothing()
    {
        var lead = NewLead();

        lead.ApplySheet(LeadSheetParser.Parse([Header, ["1", "Анастасія", "L&S Distributions", "Не взяли"]]).Value.Rows[0], Now);

        Assert.That(lead.OwnerUserId, Is.Null);
        Assert.That(lead.CallCount, Is.EqualTo(0));
        Assert.That(Events(lead), Is.Empty);
    }

    [Test]
    public void Adding_and_assigning_a_lead_are_listed()
    {
        var vadym = new LeadPerson(new UserId(18), "Вадим");
        var lead = Lead.CreateManual(new LeadManualDraft("ТОВ Сокіл", "+380501112233", null, null, null, null, null),
            new DateOnly(2026, 11, 16), Now).Value;

        lead.AssignOwner(Anastasia, vadym, byAdmin: true, Now);
        lead.AssignOwner(vadym, vadym, byAdmin: true, Now);

        var entries = Events(lead).Select(_describer.Describe).ToList();
        Assert.That(entries.Select(x => (x!.Action, x.Summary)), Is.EqualTo(new[]
        {
            (ActivityActions.Created, "Додано вручну"),
            (ActivityActions.Changed, "Передано менеджеру Анастасія"),
            (ActivityActions.Changed, "Передано менеджеру Вадим (був у Анастасія)"),
        }));
    }

    [Test]
    public void Describing_a_category_lists_the_old_and_new_text()
    {
        var category = LeadCategory.Create("a", null);

        category.Describe("Великі підприємства");

        var entry = _describer.Describe(Events(category).Single());
        Assert.That(entry!.Changes, Is.EqualTo(new[] { new ActivityChangeItem("Опис", null, "Великі підприємства") }));
        Assert.That(entry.Action, Is.EqualTo(ActivityActions.Changed));
    }
}
