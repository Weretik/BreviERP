using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Leads.Identifiers;
using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Results;
using System.Globalization;
using Crm.Domain.Tasks.Errors;
using Crm.Domain.Tasks.Enums;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Domain.Tasks;

/// <summary>
/// A task that Director or Admin gives to a manager (TSK-001). The manager moves it through
/// <see cref="ManagerTaskStatus"/> and ticks its steps; everything else only Director and Admin change.
/// <see cref="Version"/> grows with every change and guards against stale saves (R-12).
/// </summary>
public sealed partial class ManagerTask : DomainEventSource, IAggregateRoot
{
    private readonly List<ManagerTaskStep> _steps = [];
    private readonly List<ManagerTaskEvent> _newEvents = [];

    private ManagerTask() { }

    /// <param name="logged">False for a task imported from KeepinCRM: «Журнал дій» gets no entry (TSK-002 D5).</param>
    private ManagerTask(ManagerTaskDraft draft, ManagerTaskPerson author, DateTimeOffset now, bool logged = true)
    {
        AuthorUserId = author.UserId;
        AuthorName = author.Name;
        Status = ManagerTaskStatus.New;
        CreatedAt = now;
        UpdatedAt = now;
        Version = 1;
        Apply(draft);
        _newEvents.Add(new ManagerTaskEvent(ManagerTaskEventKind.Created, author, now, null));
        if (logged) Raise(new ManagerTaskRecorded(this, ManagerTaskEventKind.Created, null, null));
    }

    public static ManagerTask Create(ManagerTaskDraft draft, ManagerTaskPerson author, DateTimeOffset now) =>
        new(draft, author, now);

    public ManagerTaskId Id { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public UserId AssigneeUserId { get; private set; }
    public string AssigneeName { get; private set; } = null!;
    public UserId AuthorUserId { get; private set; }
    public string AuthorName { get; private set; } = null!;
    public DateTimeOffset DueAt { get; private set; }
    public bool IsUrgent { get; private set; }
    public ManagerTaskStatus Status { get; private set; }
    public Guid? CustomerPublicId { get; private set; }
    public string? CustomerName { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>The lead this task is about: its next call (LEAD-001 R-08) or a task given by hand (правка 74).</summary>
    public LeadId? LeadId { get; private set; }

    /// <summary>
    /// Made by a recorded lead call: the next call closes it and a new owner of the lead deletes it (LEAD-001 R-08). A
    /// task given by hand about a lead stays until somebody marks it done.
    /// </summary>
    public bool IsLeadCall { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public int Version { get; private set; }

    public IReadOnlyList<ManagerTaskStep> Steps => _steps;
    /// <summary>
    /// History lines this change adds. The saved history is its own records, read by a query and never loaded with the
    /// task, because it grows with every edit.
    /// </summary>
    public IReadOnlyList<ManagerTaskEvent> NewEvents => _newEvents;

    /// <summary>«ЗД-0142»: the id with the prefix, never stored.</summary>
    public static string NumberOf(long id) => "ЗД-" + id.ToString("D4", CultureInfo.InvariantCulture);

    public static ManagerTaskLane LaneOf(ManagerTaskStatus status, DateTimeOffset dueAt, bool isUrgent,
        DateTimeOffset now) =>
        status == ManagerTaskStatus.Done ? ManagerTaskLane.Done
        : dueAt < now ? ManagerTaskLane.Overdue
        : isUrgent ? ManagerTaskLane.Urgent
        : ManagerTaskLane.Active;

    public ManagerTaskLane LaneAt(DateTimeOffset now) => LaneOf(Status, DueAt, IsUrgent, now);

    /// <summary>A «Подзвонити» task made by a recorded lead call (LEAD-001 R-08).</summary>
    public static ManagerTask ForLeadCall(LeadId leadId, ManagerTaskDraft draft, ManagerTaskPerson author,
        DateTimeOffset now) => new(draft with { LeadId = leadId }, author, now) { IsLeadCall = true };

    /// <summary>
    /// «Моє завдання» of «Мій день» (LEAD-001 R-18): the signed-in person gives a task to himself, so the author is the
    /// assignee. Title, due time and description are checked here.
    /// </summary>
    /// <param name="customer">The client card it was given from (правка 19.12 п.54); null from «Мій день».</param>
    /// <param name="leadId">The lead card it was given from (правка 74).</param>
    public static DomainResult<ManagerTask> CreateOwn(string? title, string? description, DateTimeOffset dueAt,
        ManagerTaskPerson self, DateTimeOffset now, ManagerTaskCustomer? customer = null, LeadId? leadId = null)
    {
        var checkedInput = CheckOwn(title, description, dueAt);
        if (checkedInput.IsFailure) return checkedInput.Error!;
        return new ManagerTask(new ManagerTaskDraft(title!, description, self, dueAt, false, customer?.PublicId,
            customer?.Name, [], leadId), self, now);
    }

    /// <summary>
    /// «Редагувати» an own task from a client card (правка 19.12 п.54): only a task the person gave himself; title,
    /// description, due time and client change, while the lead, urgency, steps and status stay. History records the due change.
    /// </summary>
    public DomainResult EditOwn(string? title, string? description, DateTimeOffset dueAt, ManagerTaskCustomer? customer,
        ManagerTaskPerson by, DateTimeOffset now)
    {
        if (AuthorUserId != by.UserId || AssigneeUserId != by.UserId) return ManagerTaskErrors.NotOwn();
        var checkedInput = CheckOwn(title, description, dueAt);
        if (checkedInput.IsFailure) return checkedInput;
        Edit(new ManagerTaskDraft(title!, description, by, dueAt, IsUrgent, customer?.PublicId, customer?.Name,
            _steps.Select(x => new ManagerTaskStepDraft(x.Text, x.IsDone)).ToArray(), LeadId), by, now);
        return DomainResult.Success();
    }

    private static DomainResult CheckOwn(string? title, string? description, DateTimeOffset dueAt)
    {
        if (string.IsNullOrWhiteSpace(title)) return ManagerTaskErrors.TitleRequired();
        if (title.Trim().Length > ManagerTaskLimits.TitleMaxLength) return ManagerTaskErrors.TitleTooLong();
        if (description?.Trim().Length > ManagerTaskLimits.DescriptionMaxLength) return ManagerTaskErrors.DescriptionTooLong();
        if (dueAt == default) return ManagerTaskErrors.DueRequired();
        return DomainResult.Success();
    }

    /// <summary>Director or Admin saves the side panel; history records reassignment and a new due time.</summary>
    public void Edit(ManagerTaskDraft draft, ManagerTaskPerson by, DateTimeOffset now)
    {
        var reassigned = draft.Assignee.UserId != AssigneeUserId;
        var dueChanged = draft.DueAt != DueAt;
        var urgentChanged = draft.IsUrgent != IsUrgent;
        var before = Snapshot();
        Apply(draft);
        Raise(new ManagerTaskRecorded(this, ManagerTaskEventKind.Edited, null, before));

        _newEvents.Add(new ManagerTaskEvent(ManagerTaskEventKind.Edited, by, now, null));
        if (reassigned) _newEvents.Add(new ManagerTaskEvent(ManagerTaskEventKind.Reassigned, by, now, AssigneeName));
        if (dueChanged)
            _newEvents.Add(new ManagerTaskEvent(ManagerTaskEventKind.DueChanged, by, now,
                DueAt.ToString("O", CultureInfo.InvariantCulture)));
        if (urgentChanged) _newEvents.Add(UrgentEvent(by, now));
        Touch(now);
    }

    /// <summary>Returns false when the status is already the same (nothing changes, R-07).</summary>
    public bool ChangeStatus(ManagerTaskStatus status, ManagerTaskPerson by, DateTimeOffset now)
    {
        if (status == Status) return false;
        Status = status;
        CompletedAt = status == ManagerTaskStatus.Done ? now : null;
        _newEvents.Add(new ManagerTaskEvent(ManagerTaskEventKind.StatusChanged, by, now, status.ToString()));
        Raise(new ManagerTaskRecorded(this, ManagerTaskEventKind.StatusChanged, status.ToString(), null));
        Touch(now);
        return true;
    }

    public bool SetUrgent(bool isUrgent, ManagerTaskPerson by, DateTimeOffset now)
    {
        if (isUrgent == IsUrgent) return false;
        IsUrgent = isUrgent;
        _newEvents.Add(UrgentEvent(by, now));
        Raise(new ManagerTaskRecorded(this, ManagerTaskEventKind.UrgentChanged, null, null));
        Touch(now);
        return true;
    }

    /// <summary>Returns false when the step is not on this task.</summary>
    public bool MarkStep(long stepId, bool isDone, ManagerTaskPerson by, DateTimeOffset now)
    {
        var step = _steps.SingleOrDefault(x => x.Id == stepId);
        if (step is null) return false;
        if (step.IsDone == isDone) return true;
        step.Mark(isDone);
        _newEvents.Add(new ManagerTaskEvent(
            isDone ? ManagerTaskEventKind.StepChecked : ManagerTaskEventKind.StepUnchecked, by, now, step.Text));
        Raise(new ManagerTaskRecorded(this,
            isDone ? ManagerTaskEventKind.StepChecked : ManagerTaskEventKind.StepUnchecked, step.Text, null));
        Touch(now);
        return true;
    }

    /// <summary>Tells «Журнал дій» (ACT-001) that the task is being deleted; call it before removing the task.</summary>
    public void MarkDeleted() => Raise(new ManagerTaskDeleted(Id.Value, Title));

    public ManagerTaskSnapshot Snapshot() => new(Title, Description, AssigneeName, DueAt, IsUrgent, CustomerName,
        _steps.Count);

    private ManagerTaskEvent UrgentEvent(ManagerTaskPerson by, DateTimeOffset now) =>
        new(ManagerTaskEventKind.UrgentChanged, by, now, IsUrgent ? "true" : "false");

    private void Apply(ManagerTaskDraft draft)
    {
        Title = draft.Title.Trim();
        Description = string.IsNullOrWhiteSpace(draft.Description) ? null : draft.Description.Trim();
        AssigneeUserId = draft.Assignee.UserId;
        AssigneeName = draft.Assignee.Name;
        DueAt = draft.DueAt.ToUniversalTime();
        IsUrgent = draft.IsUrgent;
        CustomerPublicId = draft.CustomerPublicId;
        CustomerName = draft.CustomerPublicId is null ? null : draft.CustomerName;
        if (draft.LeadId != LeadId) IsLeadCall = false;
        LeadId = draft.LeadId;
        _steps.Clear();
        _steps.AddRange(draft.Steps.Select((x, i) => new ManagerTaskStep(i, x.Text.Trim(), x.IsDone)));
    }

    /// <summary>
    /// Links a task that has no client to the card it is about (CARD-001): history says so, nothing else changes, and a
    /// task still following KeepinCRM keeps following it. False when the task already has a client.
    /// </summary>
    public bool LinkCustomer(ManagerTaskCustomer customer, DateTimeOffset now)
    {
        if (CustomerPublicId is not null) return false;
        var followsKeepinCrm = KeepinCrmSyncedVersion == Version;
        CustomerPublicId = customer.PublicId;
        CustomerName = customer.Name;
        _newEvents.Add(new ManagerTaskEvent(ManagerTaskEventKind.CustomerLinked, ManagerTaskPerson.Automatic, now,
            customer.Name));
        Touch(now);
        if (followsKeepinCrm) KeepinCrmSyncedVersion = Version;
        return true;
    }

    private void Touch(DateTimeOffset now)
    {
        UpdatedAt = now;
        Version++;
    }
}
