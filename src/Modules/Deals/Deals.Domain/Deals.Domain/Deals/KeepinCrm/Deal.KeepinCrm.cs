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
        return deal;
    }

    /// <summary>
    /// Brings the deal in line with a newer KeepinCRM snapshot: fields and lines; the lines are replaced as a whole.
    /// True when anything changed; an unchanged snapshot touches nothing, not even <see cref="UpdatedAt"/>.
    /// </summary>
    public DomainResult<bool> RefreshFromKeepinCrm(DateTimeOffset? keepinCrmUpdatedAt, DealDetails details,
        IReadOnlyList<DealLineContent> lines, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var check = CheckLines(lines);
        if (check.IsFailure) return check.Error!;

        var changed = Apply(details, lines, now);
        if (changed) KeepinCrmUpdatedAt = keepinCrmUpdatedAt?.ToUniversalTime();
        return changed;
    }
}
