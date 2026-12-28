using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Features.MyDay.Commands.CreateOwnTask;
using Crm.Application.Features.MyDay.Queries.GetMyDay;
using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.ValueObjects;
using Identity.Domain.Authorization;
using Identity.Domain.Authorization.Roles;

namespace UnitTests.Crm.MyDay;

/// <summary>«Мій день» (LEAD-001 R-17, R-18): task groups, own tasks and the page right.</summary>
public sealed class MyDayRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private static readonly ManagerTaskPerson Vadym = new(new UserId(18), "Вадим");

    [TestCase(1, 18, false, false, MyDayTaskGroup.FromManager)]
    [TestCase(18, 18, false, false, MyDayTaskGroup.Own)]
    [TestCase(18, 18, false, true, MyDayTaskGroup.Crm)]
    [TestCase(1, 18, true, false, MyDayTaskGroup.Crm)]
    public void A_link_makes_a_crm_task_else_the_author_decides(int author, int assignee, bool customer, bool lead,
        string group)
    {
        Assert.That(MyDayTaskGroup.Of(author, assignee, customer ? Guid.NewGuid() : null, lead ? 5 : null), Is.EqualTo(group));
    }

    [Test]
    public void An_own_task_has_the_same_author_and_assignee()
    {
        var task = ManagerTask.CreateOwn(" Підготувати КП ", null, Now.AddHours(3), Vadym, Now).Value;

        Assert.Multiple(() =>
        {
            Assert.That((task.Title, task.AuthorUserId, task.AssigneeUserId), Is.EqualTo(("Підготувати КП", Vadym.UserId, Vadym.UserId)));
            Assert.That((task.LeadId, task.CustomerPublicId, task.IsUrgent), Is.EqualTo(((LeadId?)null, (Guid?)null, false)));
            Assert.That(MyDayTaskGroup.Of(task.AuthorUserId.Value, task.AssigneeUserId.Value, task.CustomerPublicId, null),
                Is.EqualTo(MyDayTaskGroup.Own));
        });
    }

    [Test]
    public void An_own_task_from_a_client_card_keeps_the_client_and_only_its_author_edits_it()
    {
        var agro = new ManagerTaskCustomer(Guid.NewGuid(), "ТОВ «Агро»");
        var task = ManagerTask.CreateOwn("Подзвонити", null, Now.AddHours(3), Vadym, Now, agro).Value;
        var version = task.Version;

        var edited = task.EditOwn("Написати", "Надіслати КП", Now.AddDays(1), agro, Vadym, Now.AddMinutes(5));
        var other = task.EditOwn("Чуже", null, Now.AddDays(1), agro, new ManagerTaskPerson(new UserId(19), "Олена"), Now);

        Assert.Multiple(() =>
        {
            Assert.That(edited.IsSuccess, Is.True);
            Assert.That((task.Title, task.Description, task.DueAt, task.CustomerPublicId, task.CustomerName),
                Is.EqualTo(("Написати", "Надіслати КП", Now.AddDays(1), (Guid?)agro.PublicId, "ТОВ «Агро»")));
            Assert.That(task.Version, Is.EqualTo(version + 1));
            Assert.That(other.Error?.Code, Is.EqualTo("Crm.Task.NotOwn"));
            Assert.That(task.EditOwn(" ", null, Now, agro, Vadym, Now).Error?.Code, Is.EqualTo("Crm.Task.Title.Required"));
        });
    }

    [Test]
    public void A_task_given_about_a_lead_is_not_a_lead_call_task_and_keeps_the_lead_when_edited()
    {
        var lead = new LeadId(5);
        var task = ManagerTask.CreateOwn("Подзвонити", null, Now.AddHours(3), Vadym, Now, leadId: lead).Value;
        task.EditOwn("Написати", null, Now.AddDays(1), null, Vadym, Now);
        var call = ManagerTask.ForLeadCall(lead, new ManagerTaskDraft("Подзвонити: Агро", null, Vadym, Now, false, null, null, []), Vadym, Now);
        var stillCall = (call.LeadId, call.IsLeadCall);
        call.Edit(new ManagerTaskDraft("Інший лід", null, Vadym, Now, false, null, null, [], new LeadId(6)), Vadym, Now);

        Assert.Multiple(() =>
        {
            Assert.That((task.LeadId, task.IsLeadCall), Is.EqualTo(((LeadId?)lead, false)));
            Assert.That(stillCall, Is.EqualTo(((LeadId?)lead, true)));
            Assert.That((call.LeadId, call.IsLeadCall), Is.EqualTo(((LeadId?)new LeadId(6), false)));
        });
    }

    [Test]
    public void An_own_task_checks_its_title_description_and_due_time()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ManagerTask.CreateOwn(" ", null, Now, Vadym, Now).Error?.Code, Is.EqualTo("Crm.Task.Title.Required"));
            Assert.That(ManagerTask.CreateOwn(new string('а', 201), null, Now, Vadym, Now).Error?.Code,
                Is.EqualTo("Crm.Task.Title.TooLong"));
            Assert.That(ManagerTask.CreateOwn("Т", new string('а', 4001), Now, Vadym, Now).Error?.Code,
                Is.EqualTo("Crm.Task.Description.TooLong"));
            Assert.That(ManagerTask.CreateOwn("Т", null, default, Vadym, Now).Error?.Code, Is.EqualTo("Crm.Task.Due.Required"));
        });
    }

    [Test]
    public void The_own_task_input_is_checked_in_ukrainian()
    {
        var validator = new CreateOwnTaskValidator();

        Assert.Multiple(() =>
        {
            Assert.That(validator.Validate(new CreateOwnTaskCommand(18, new CreateOwnTaskInput("Т", Now, null))).IsValid, Is.True);
            Assert.That(validator.Validate(new CreateOwnTaskCommand(18, new CreateOwnTaskInput("", Now, null)))
                .Errors.Single().ErrorMessage, Is.EqualTo("Вкажіть назву завдання."));
            Assert.That(validator.Validate(new CreateOwnTaskCommand(18, new CreateOwnTaskInput("Т", default, null)))
                .Errors.Single().ErrorMessage, Is.EqualTo("Вкажіть строк завдання."));
        });
    }

    [Test]
    public void My_day_is_a_page_for_admin_and_manager_also_for_roles_saved_before()
    {
        var area = AccessCatalog.Find(AccessCatalog.MyDay)!;

        Assert.Multiple(() =>
        {
            Assert.That(area.Group, Is.EqualTo("Менеджер сервісу"));
            Assert.That(area.Actions, Is.EqualTo(AccessAction.View | AccessAction.Edit));
            Assert.That(area.DefaultsForSavedRoles, Is.True);
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Manager)[AccessCatalog.MyDay], Is.EqualTo(AccessAction.View | AccessAction.Edit));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Admin)[AccessCatalog.MyDay], Is.EqualTo(AccessAction.View | AccessAction.Edit));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Accountant), Does.Not.ContainKey(AccessCatalog.MyDay));
            Assert.That(AccessCatalog.Areas.Select(x => x.Key).ToList().IndexOf(AccessCatalog.MyDay),
                Is.LessThan(AccessCatalog.Areas.Select(x => x.Key).ToList().IndexOf(AccessCatalog.Leads)));
        });
    }
}
