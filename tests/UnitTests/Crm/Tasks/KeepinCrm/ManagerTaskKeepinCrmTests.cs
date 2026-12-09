using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.Enums;
using Crm.Domain.Tasks.KeepinCrm;
using Crm.Domain.Tasks.ValueObjects;

namespace UnitTests.Crm.Tasks.KeepinCrm;

/// <summary>A KeepinCRM task as a manager task: import and refresh against changes made in Brevi (TSK-002 R-02, R-05).</summary>
public sealed class ManagerTaskKeepinCrmTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private static readonly ManagerTaskPerson Olha = new(new UserId(17), "Ольга");
    private static readonly ManagerTaskPerson Director = new(new UserId(1), "Директор");

    private static ManagerTaskKeepinCard Card(string title = "Зателефонувати клієнту", DateTimeOffset? completed = null,
        Guid? customer = null, LeadId? lead = null, bool urgent = false) =>
        new(new KeepinCrmTaskId(25789589), title, "Уточнити дату доставки", Olha, Director, Now.AddDays(1), urgent, completed, customer,
            customer is null ? null : "ТОВ Вектум", lead);

    private static ManagerTask Imported(ManagerTaskKeepinCard? card = null) =>
        ManagerTask.ImportFromKeepinCrm(card ?? Card(), Now).Value;

    [Test]
    public void An_open_task_is_new_for_its_assignee_and_remembers_its_KeepinCRM_id()
    {
        var task = Imported();

        Assert.Multiple(() =>
        {
            Assert.That((task.KeepinCrmTaskId?.Value, task.KeepinCrmSyncedVersion, task.Version), Is.EqualTo(((long?)25789589, (int?)1, 1)));
            Assert.That((task.Status, task.CompletedAt), Is.EqualTo((ManagerTaskStatus.New, (DateTimeOffset?)null)));
            Assert.That((task.AssigneeName, task.AuthorName), Is.EqualTo(("Ольга", "Директор")));
            Assert.That(task.Description, Is.EqualTo("Уточнити дату доставки"));
            Assert.That(task.IsChangedInBrevi, Is.False);
            Assert.That(task.NewEvents.Single().Kind, Is.EqualTo(ManagerTaskEventKind.Created));
            Assert.That(((IHasDomainEvents)task).DomainEvents, Is.Empty, "no «Журнал дій» entry per imported task");
        });
    }

    [Test]
    public void A_completed_task_is_done_at_its_KeepinCRM_completion_time()
    {
        var task = Imported(Card(completed: Now.AddDays(-3)));

        Assert.That((task.Status, task.CompletedAt), Is.EqualTo((ManagerTaskStatus.Done, (DateTimeOffset?)Now.AddDays(-3))));
    }

    [Test]
    public void A_client_wins_over_a_lead_and_a_lead_alone_is_kept()
    {
        var customer = Guid.NewGuid();
        var both = Imported(Card(customer: customer, lead: new LeadId(5)));
        var lead = Imported(Card(lead: new LeadId(5)));

        Assert.Multiple(() =>
        {
            Assert.That((both.CustomerPublicId, both.CustomerName, both.LeadId),
                Is.EqualTo(((Guid?)customer, "ТОВ Вектум", (LeadId?)null)));
            Assert.That((lead.CustomerPublicId, lead.LeadId), Is.EqualTo(((Guid?)null, (LeadId?)new LeadId(5))));
        });
    }

    [Test]
    public void A_task_without_a_title_is_refused()
    {
        var result = ManagerTask.ImportFromKeepinCrm(Card(title: " "), Now);

        Assert.That(result.Error!.Code, Is.EqualTo("Crm.Task.Title.Required"));
    }

    [Test]
    public void The_same_snapshot_changes_nothing()
    {
        var task = Imported();

        var outcome = task.RefreshFromKeepinCrm(Card(), Director, Now.AddHours(1)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(outcome, Is.EqualTo(KeepinCrmRefreshOutcome.Unchanged));
            Assert.That((task.Version, task.UpdatedAt), Is.EqualTo((1, Now)));
        });
    }

    [Test]
    public void A_newer_snapshot_is_applied_and_stays_refreshable()
    {
        var task = Imported();

        var first = task.RefreshFromKeepinCrm(Card(title: "Нова назва", completed: Now, urgent: true), Director,
            Now.AddHours(1)).Value;
        var second = task.RefreshFromKeepinCrm(Card(title: "Ще новіша"), Director, Now.AddHours(2)).Value;

        Assert.Multiple(() =>
        {
            Assert.That((first, second), Is.EqualTo((KeepinCrmRefreshOutcome.Updated, KeepinCrmRefreshOutcome.Updated)));
            Assert.That((task.Title, task.Status, task.CompletedAt, task.IsUrgent),
                Is.EqualTo(("Ще новіша", ManagerTaskStatus.New, (DateTimeOffset?)null, false)));
            Assert.That((task.Version, task.KeepinCrmSyncedVersion, task.UpdatedAt), Is.EqualTo((3, (int?)3, Now.AddHours(2))));
            Assert.That(task.NewEvents.Last().Details, Is.EqualTo("KeepinCRM"));
        });
    }

    [Test]
    public void A_task_changed_in_Brevi_is_never_overwritten_by_KeepinCRM()
    {
        var task = Imported();
        task.ChangeStatus(ManagerTaskStatus.InProgress, Olha, Now.AddMinutes(5));

        var outcome = task.RefreshFromKeepinCrm(Card(title: "Інша назва"), Director, Now.AddHours(1)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(outcome, Is.EqualTo(KeepinCrmRefreshOutcome.ChangedInBrevi));
            Assert.That(task.IsChangedInBrevi, Is.True);
            Assert.That((task.Title, task.Status, task.Version),
                Is.EqualTo(("Зателефонувати клієнту", ManagerTaskStatus.InProgress, 2)));
        });
    }

    [Test]
    public void A_task_made_in_Brevi_is_not_from_KeepinCRM()
    {
        var task = ManagerTask.CreateOwn("Своє", null, Now, Olha, Now).Value;

        Assert.That((task.KeepinCrmTaskId?.Value, task.IsChangedInBrevi), Is.EqualTo(((long?)null, false)));
    }
}
