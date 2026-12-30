using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Crm.Domain.Leads.Identifiers;
using BuildingBlocks.Domain.Entity;
using Crm.Domain.Leads.Errors;
using Crm.Domain.Leads.Events;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Domain.Leads;

/// <summary>
/// A company to call (LEAD-001): from the sheet «Лиды Brevi», from KeepinCRM or added in the admin (<see cref="Source"/>,
/// R-13). The source owns what is known about the company (Sources/); the admin owns the calling work: who has it, the
/// stage, the calls and the next contact. <see cref="Version"/> grows with every change of the work and guards against
/// two people at once.
/// </summary>
public sealed partial class Lead : DomainEventSource, IAggregateRoot
{
    private readonly List<LeadCall> _calls = [];

    private Lead() { }

    public LeadId Id { get; private set; }

    /// <summary>Where the lead came from first (R-13); a later link to another source keeps it.</summary>
    public LeadSource Source { get; private set; }

    /// <summary>
    /// The «ID» column of the sheet: the number managers search by. The AI may repeat it, so it is not a key. Null for a
    /// lead that is not in the sheet.
    /// </summary>
    public int? SourceId { get; private set; }

    /// <summary>The KeepinCRM client id of a KeepinCRM lead or of a lead linked to one (R-16); unique.</summary>
    public long? KeepinCrmClientId { get; private set; }

    /// <summary>The company name reduced by <see cref="KeyOf"/>: the key every source matches leads by (owner, 2026-11-08).</summary>
    public string NameKey { get; private set; } = null!;

    public DateOnly? AddedOn { get; private set; }
    public string? Category { get; private set; }
    public string Company { get; private set; } = null!;
    public string? Region { get; private set; }
    public string? Industry { get; private set; }
    public string? Scale { get; private set; }
    public string? Signal { get; private set; }
    public DateOnly? SignalDate { get; private set; }
    public string? FactOrPlan { get; private set; }
    public string? SignalUrl { get; private set; }
    public string? VolumeReason { get; private set; }
    public string? Offer { get; private set; }
    public string? Website { get; private set; }
    public string? Contacts { get; private set; }
    public string? WhomToCall { get; private set; }
    public string? TenderCheck { get; private set; }
    public string? CallReason { get; private set; }
    public string? Reliability { get; private set; }
    public string? Email { get; private set; }

    /// <summary>The comment written when the lead was added in the admin, or the KeepinCRM comment (R-15, R-16).</summary>
    public string? Note { get; private set; }

    /// <summary>The manager columns of the sheet at the first sync («Кто взял», «Результат звонка», …).</summary>
    public string? SheetNotes { get; private set; }

    /// <summary>Not written since R-12 (2026-12-09); the column is dropped in a later release.</summary>
    public string? SheetOwner { get; private set; }

    /// <summary>Not written since R-12 (2026-12-09); the column is dropped in a later release.</summary>
    public string? SheetResult { get; private set; }

    /// <summary>False when the row disappeared from the sheet or the lead was never in it; the lead and its calls stay.</summary>
    public bool InSheet { get; private set; }

    /// <summary>The «Додати лід» attempt (R-15); a repeat with the same id returns this lead (unique).</summary>
    public Guid? RequestId { get; private set; }

    /// <summary>Hash of what the «Додати лід» request asked for; a repeat with other data answers 409.</summary>
    public string? RequestHash { get; private set; }

    public UserId? OwnerUserId { get; private set; }
    public string? OwnerName { get; private set; }
    public DateTimeOffset? TakenAt { get; private set; }
    public LeadStage Stage { get; private set; }
    public string? LastResultName { get; private set; }

    /// <summary>The outcome of <see cref="LastResultName"/>, for the colour of the table cell (R-19).</summary>
    public LeadOutcome? LastOutcome { get; private set; }

    /// <summary>The comment of the latest call that had one (R-19).</summary>
    public string? LastComment { get; private set; }

    public DateTimeOffset? LastCallAt { get; private set; }
    public DateTimeOffset? NextContactAt { get; private set; }
    public int CallCount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset SyncedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public int Version { get; private set; }

    public IReadOnlyList<LeadCall> Calls => _calls;

    public bool IsOpen => Stage is not (LeadStage.Client or LeadStage.Closed);

    public bool IsOwnedBy(UserId userId) => OwnerUserId == userId;

    /// <summary>Takes a free lead (R-04). False when somebody else already has it.</summary>
    public bool Take(LeadPerson by, DateTimeOffset now)
    {
        if (OwnerUserId == by.UserId) return true;
        if (!TakeFor(by, now)) return false;
        Raise(new LeadTaken(this));
        return true;
    }

    private bool TakeFor(LeadPerson by, DateTimeOffset now)
    {
        if (OwnerUserId == by.UserId) return true;
        if (OwnerUserId is not null) return false;
        OwnerUserId = by.UserId;
        OwnerName = by.Name;
        TakenAt = now;
        if (Stage == LeadStage.New) Stage = LeadStage.InWork;
        Touch(now);
        return true;
    }

    /// <summary>
    /// «Менеджер» of the table (R-14). <paramref name="owner"/> null frees the lead. Without <paramref name="byAdmin"/>
    /// the actor only takes a free lead for himself or gives back his own; Admin (the director included) gives any open
    /// lead to anybody or frees it. Assigning the same owner again changes nothing.
    /// </summary>
    public DomainResult AssignOwner(LeadPerson? owner, LeadPerson by, bool byAdmin, DateTimeOffset now)
    {
        if (IsConverted) return LeadErrors.AlreadyClient(ConvertedCustomerName);
        if (owner is null)
        {
            if (OwnerUserId is null) return DomainResult.Success();
            if (!byAdmin && OwnerUserId != by.UserId) return LeadErrors.ReleaseForbidden();
            Release(now);
            return DomainResult.Success();
        }

        if (!byAdmin && owner.UserId != by.UserId) return LeadErrors.OnlyForSelf();
        if (OwnerUserId == owner.UserId) return DomainResult.Success();
        if (!IsOpen) return LeadErrors.Closed();
        if (OwnerUserId is not null && !byAdmin) return LeadErrors.TakenBy(OwnerName);

        if (OwnerUserId is null && owner.UserId == by.UserId)
        {
            Take(owner, now);
            return DomainResult.Success();
        }

        var former = OwnerName;
        OwnerUserId = owner.UserId;
        OwnerName = owner.Name;
        TakenAt = now;
        if (Stage == LeadStage.New) Stage = LeadStage.InWork;
        Touch(now);
        Raise(new LeadOwnerAssigned(this, owner.Name, former));
        return DomainResult.Success();
    }

    /// <summary>Gives the lead back to «Вільні»; calls stay, the next contact is cleared (R-04).</summary>
    public void Release(DateTimeOffset now)
    {
        if (OwnerName is { } owner) Raise(new LeadReleased(this, owner));
        OwnerUserId = null;
        OwnerName = null;
        TakenAt = null;
        NextContactAt = null;
        if (IsOpen) Stage = CallCount == 0 ? LeadStage.New : LeadStage.InWork;
        Touch(now);
    }

    /// <summary>
    /// Records a call by the owner (R-06, R-07). <paramref name="nextContactAt"/> must already be checked against the
    /// result: required for callback, talking and offer, cleared when the result closes the lead.
    /// </summary>
    public LeadCall RecordCall(LeadPerson by, LeadCallResult result, string? comment, DateTimeOffset? nextContactAt,
        DateTimeOffset now, RequestKey? request = null)
    {
        var next = result.Outcome.Closes() ? null : nextContactAt;
        var call = new LeadCall(by, result, comment, next, now, request);
        _calls.Add(call);
        Stage = result.Outcome.Stage();
        LastResultName = result.Name;
        LastOutcome = result.Outcome;
        if (call.Comment is not null) LastComment = call.Comment;
        LastCallAt = now;
        NextContactAt = next;
        CallCount++;
        Touch(now);
        Raise(new LeadCallRecorded(this, result.Name, call.Comment, call.NextContactAt));
        return call;
    }

    private void Touch(DateTimeOffset now)
    {
        UpdatedAt = now;
        Version++;
    }

    private static string? Text(string? value, int max) => LeadLimits.Cut(value, max);
}
