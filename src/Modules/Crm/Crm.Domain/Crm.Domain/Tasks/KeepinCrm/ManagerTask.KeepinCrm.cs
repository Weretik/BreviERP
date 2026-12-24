using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Tasks.Enums;
using Crm.Domain.Tasks.Errors;
using Crm.Domain.Tasks.KeepinCrm;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Domain.Tasks;

/// <summary>
/// Tasks imported from KeepinCRM (TSK-002): the KeepinCRM task id and the version the last import wrote. Removable with
/// the import once KeepinCRM is switched off; the tasks themselves stay ordinary tasks.
/// </summary>
public sealed partial class ManagerTask
{
    /// <summary>The KeepinCRM task this task was imported from; unique among tasks.</summary>
    public KeepinCrmTaskId? KeepinCrmTaskId { get; private set; }

    /// <summary>
    /// <see cref="Version"/> right after the last import or refresh. Any change in Brevi raises the version, so a
    /// different value means the task was changed in Brevi and KeepinCRM no longer overwrites it (TSK-002 R-05).
    /// </summary>
    public int? KeepinCrmSyncedVersion { get; private set; }

    public bool IsChangedInBrevi => KeepinCrmSyncedVersion is { } synced && synced != Version;

    /// <summary>A task from a KeepinCRM task seen for the first time: new, or done at its completion time.</summary>
    public static DomainResult<ManagerTask> ImportFromKeepinCrm(ManagerTaskKeepinCard card, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (Check(card) is { } error) return error;

        var task = new ManagerTask(DraftOf(card), card.Author, now, logged: false)
        {
            KeepinCrmTaskId = card.KeepinCrmTaskId,
        };
        task.ApplyKeepinState(card);
        task.KeepinCrmSyncedVersion = task.Version;
        return task;
    }

    /// <summary>
    /// Brings the task in line with a newer KeepinCRM snapshot unless it was changed in Brevi since the import. An
    /// unchanged snapshot touches nothing, not even <see cref="UpdatedAt"/> or <see cref="Version"/>.
    /// </summary>
    public DomainResult<KeepinCrmRefreshOutcome> RefreshFromKeepinCrm(ManagerTaskKeepinCard card,
        ManagerTaskPerson by, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (Check(card) is { } error) return error;
        if (IsChangedInBrevi) return KeepinCrmRefreshOutcome.ChangedInBrevi;

        var before = KeepinFingerprint();
        var draft = KeepingLink(DraftOf(card));
        var after = (draft.Title.Trim(), string.IsNullOrWhiteSpace(draft.Description) ? null : draft.Description.Trim(),
            draft.Assignee.UserId, draft.Assignee.Name, draft.DueAt.ToUniversalTime(), draft.IsUrgent,
            StatusOf(card), card.CompletedAt?.ToUniversalTime(), draft.CustomerPublicId,
            draft.CustomerPublicId is null ? null : draft.CustomerName, LeadOf(card));
        if (before == after) return KeepinCrmRefreshOutcome.Unchanged;

        Apply(draft);
        ApplyKeepinState(card);
        _newEvents.Add(new ManagerTaskEvent(ManagerTaskEventKind.Edited, by, now, "KeepinCRM"));
        Touch(now);
        KeepinCrmSyncedVersion = Version;
        return KeepinCrmRefreshOutcome.Updated;
    }

    private (string, string?, UserId, string, DateTimeOffset, bool,
        ManagerTaskStatus, DateTimeOffset?, Guid?, string?, LeadId?) KeepinFingerprint() =>
        (Title, Description, AssigneeUserId, AssigneeName, DueAt, IsUrgent, Status, CompletedAt, CustomerPublicId,
            CustomerName, LeadId);

    private void ApplyKeepinState(ManagerTaskKeepinCard card)
    {
        Status = StatusOf(card);
        CompletedAt = card.CompletedAt?.ToUniversalTime();
        LeadId = LeadOf(card);
    }

    private static ManagerTaskStatus StatusOf(ManagerTaskKeepinCard card) =>
        card.CompletedAt is null ? ManagerTaskStatus.New : ManagerTaskStatus.Done;

    /// <summary>A client wins over a lead: one KeepinCRM client id is never both.</summary>
    private static LeadId? LeadOf(ManagerTaskKeepinCard card) =>
        card.CustomerPublicId is null ? card.LeadId : null;

    /// <summary>A KeepinCRM card without a client does not take away the client Brevi linked (CARD-001).</summary>
    private ManagerTaskDraft KeepingLink(ManagerTaskDraft draft) =>
        draft.CustomerPublicId is null && CustomerPublicId is not null
            ? draft with { CustomerPublicId = CustomerPublicId, CustomerName = CustomerName }
            : draft;

    private static ManagerTaskDraft DraftOf(ManagerTaskKeepinCard card) =>
        new(card.Title, card.Description, card.Assignee, card.DueAt, card.IsUrgent, card.CustomerPublicId,
            card.CustomerName, []);

    private static Error? Check(ManagerTaskKeepinCard card)
    {
        if (string.IsNullOrWhiteSpace(card.Title)) return ManagerTaskErrors.TitleRequired();
        if (card.Title.Trim().Length > ManagerTaskLimits.TitleMaxLength) return ManagerTaskErrors.TitleTooLong();
        if (card.Description?.Trim().Length > ManagerTaskLimits.DescriptionMaxLength)
            return ManagerTaskErrors.DescriptionTooLong();
        if (card.DueAt == default) return ManagerTaskErrors.DueRequired();
        return null;
    }
}
