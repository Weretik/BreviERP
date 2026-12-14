namespace Deals.Contracts.Links;

/// <summary>
/// Port for a module that links its records to a deal (DEAL-003 D4, ADR-0019): before a deal is deleted, «Угоди» asks
/// every registered counter how many records point at it and warns the admin. Deleting a deal never deletes them.
/// </summary>
public interface IDealLinkCounter
{
    /// <summary>The kinds of linked records of this module with their counts; an empty list when none.</summary>
    Task<IReadOnlyList<DealLinkCount>> CountAsync(Guid dealId, CancellationToken cancellationToken);
}
