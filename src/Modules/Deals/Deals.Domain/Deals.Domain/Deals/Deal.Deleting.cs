namespace Deals.Domain.Deals;

/// <summary>
/// «Видалити» (DEAL-003 D4): a deal is hidden, not erased, so the KeepinCRM import sees it and does not bring it back.
/// Linked records of other modules are never touched.
/// </summary>
public sealed partial class Deal
{
    /// <summary>When the deal was deleted in Brevi; null while it is shown.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public bool IsDeleted => DeletedAt is not null;

    /// <summary>Hides the deal and raises <see cref="Version"/>; a deleted deal is not found again.</summary>
    public DomainResult Delete(DateTimeOffset now)
    {
        if (IsDeleted) return DealErrors.NotFound;
        DeletedAt = now;
        UpdatedAt = now;
        Version++;
        return DomainResult.Success();
    }
}
