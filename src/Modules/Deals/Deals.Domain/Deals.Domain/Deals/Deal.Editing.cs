using BuildingBlocks.Domain;
using Deals.Domain.Deals.ValueObjects;

namespace Deals.Domain.Deals;

/// <summary>
/// Deals made and changed in Brevi (DEAL-002): a new deal always has a client of «Клієнти» and keeps the client's request
/// key (idempotency rules 2); an edit replaces the details and lines as a whole and raises <see cref="Version"/>.
/// </summary>
public sealed partial class Deal
{
    /// <summary>The <c>requestId</c> of the «Нова угода» that made this deal; unique among deals.</summary>
    public Guid? RequestId { get; private set; }

    /// <summary>SHA-256 of that request without its id: the same id with other data is a conflict.</summary>
    public string? RequestHash { get; private set; }

    /// <summary>
    /// «Дата передоплати» (DEAL-004 R-01), a Kyiv day; empty means no prepayment. Set only in Brevi: KeepinCRM has no such
    /// field, so a refresh leaves it alone.
    /// </summary>
    public DateOnly? PrepaidOn { get; private set; }

    /// <summary>«Нова угода» (DEAL-002 R-01): a deal of a client of «Клієнти» with its lines.</summary>
    public static DomainResult<Deal> Create(DealDetails details, IReadOnlyList<DealLineContent> lines,
        RequestKey? request, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (!details.Customer.IsLinked) return DealErrors.CustomerRequired;
        var check = CheckBrevi(details, lines);
        if (check.IsFailure) return check.Error!;

        var deal = new Deal(DealId.New(now), now) { RequestId = request?.Id, RequestHash = request?.Hash };
        deal.Apply(details, lines, now);
        deal.Version = 0;
        return deal;
    }

    /// <summary>
    /// A change in Brevi (DEAL-002 R-03): true when anything differed. A deal linked to a client keeps one; an imported
    /// deal whose client was never found may stay with the name only. The first change detaches an imported deal from
    /// KeepinCRM (D4).
    /// </summary>
    public DomainResult<bool> Edit(DealDetails details, IReadOnlyList<DealLineContent> lines, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (CustomerPublicId is not null && !details.Customer.IsLinked) return DealErrors.CustomerRequired;
        var check = CheckBrevi(details, lines);
        if (check.IsFailure) return check.Error!;
        return Apply(details, lines, now);
    }

    /// <summary>
    /// Marks, moves or clears the prepayment day (DEAL-004 R-01), not after <paramref name="today"/> in Kyiv; true when it
    /// differed.
    /// </summary>
    public DomainResult<bool> MarkPrepaid(DateOnly? prepaidOn, DateOnly today, DateTimeOffset now)
    {
        if (PrepaidOn == prepaidOn) return false;
        if (prepaidOn > today) return DealErrors.PrepaidInFuture;
        PrepaidOn = prepaidOn;
        UpdatedAt = now;
        Version++;
        return true;
    }

    /// <summary>Rules a deal typed in Brevi follows on top of the shared ones (R-04).</summary>
    private static DomainResult CheckBrevi(DealDetails details, IReadOnlyList<DealLineContent> lines)
    {
        if (details.Total.Amount < 0) return DealErrors.TotalNegative;
        if (details.ClosedAt < details.OpenedAt) return DealErrors.ClosedBeforeOpened;
        return CheckLines(lines);
    }
}
