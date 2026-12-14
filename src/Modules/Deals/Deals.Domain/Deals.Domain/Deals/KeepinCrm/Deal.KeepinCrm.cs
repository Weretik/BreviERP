using Deals.Domain.Deals.KeepinCrm;
using Deals.Domain.Deals.ValueObjects;

namespace Deals.Domain.Deals;

/// <summary>
/// The KeepinCRM part of a deal (DEAL-001 D4): the agreement id and its last change time. Removable with the import
/// once KeepinCRM is switched off.
/// </summary>
public sealed partial class Deal
{
    /// <summary>The KeepinCRM agreement this deal was imported from; unique among deals.</summary>
    public KeepinCrmAgreementId? KeepinCrmAgreementId { get; private set; }

    /// <summary>KeepinCRM <c>updated_at</c> of the snapshot last applied.</summary>
    public DateTimeOffset? KeepinCrmUpdatedAt { get; private set; }

    /// <summary>
    /// <see cref="Version"/> right after the last import or refresh. Any change in Brevi raises the version, so a
    /// different value means the deal was changed in Brevi and KeepinCRM no longer overwrites it (DEAL-002 D4).
    /// </summary>
    public int? KeepinCrmSyncedVersion { get; private set; }

    public bool IsChangedInBrevi => KeepinCrmSyncedVersion is { } synced && synced != Version;

    /// <summary>A deal from a KeepinCRM agreement seen for the first time.</summary>
    public static DomainResult<Deal> ImportFromKeepinCrm(KeepinCrmAgreementId agreementId,
        DateTimeOffset? keepinCrmUpdatedAt, DealDetails details, IReadOnlyList<DealLineContent> lines, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var check = CheckLines(lines);
        if (check.IsFailure) return check.Error!;

        var deal = new Deal(DealId.New(now), now)
        {
            KeepinCrmAgreementId = agreementId,
            KeepinCrmUpdatedAt = keepinCrmUpdatedAt?.ToUniversalTime()
        };
        deal.Apply(details, lines, now);
        deal.Version = 0;
        deal.KeepinCrmSyncedVersion = 0;
        return deal;
    }

    /// <summary>
    /// Brings the deal in line with a newer KeepinCRM snapshot: fields and lines; the lines are replaced as a whole.
    /// An unchanged snapshot touches nothing, not even <see cref="UpdatedAt"/>; a deal deleted in Brevi stays deleted; a
    /// deal changed in Brevi is left as it is, except that a responsible typed only as a name gets the employee the
    /// snapshot matched to the same name (DEAL-003 D3).
    /// </summary>
    public DomainResult<KeepinCrmDealRefresh> RefreshFromKeepinCrm(DateTimeOffset? keepinCrmUpdatedAt, DealDetails details,
        IReadOnlyList<DealLineContent> lines, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var check = CheckLines(lines);
        if (check.IsFailure) return check.Error!;
        if (IsDeleted) return KeepinCrmDealRefresh.DeletedInBrevi;
        if (IsChangedInBrevi)
        {
            LinkResponsible(details.Responsible, now);
            return KeepinCrmDealRefresh.ChangedInBrevi;
        }

        if (!Apply(details, lines, now)) return KeepinCrmDealRefresh.Unchanged;
        KeepinCrmUpdatedAt = keepinCrmUpdatedAt?.ToUniversalTime();
        KeepinCrmSyncedVersion = Version;
        return KeepinCrmDealRefresh.Updated;
    }

    private void LinkResponsible(ValueObjects.DealResponsible responsible, DateTimeOffset now)
    {
        if (ResponsibleUserId is not null || responsible.UserId is null || ResponsibleName != responsible.Name) return;
        ResponsibleUserId = responsible.UserId;
        UpdatedAt = now;
        Version++;
    }
}
