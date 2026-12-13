namespace Deals.Application.Abstractions;

/// <summary>Deals with their lines for commands; never saves on its own (the handler saves once).</summary>
public interface IDealRepository
{
    /// <summary>The deals imported from these KeepinCRM agreements, with lines, in one query.</summary>
    Task<IReadOnlyList<Deal>> ListByKeepinCrmAgreementIdsAsync(IReadOnlyCollection<KeepinCrmAgreementId> ids,
        CancellationToken cancellationToken);

    /// <summary>One deal with its lines, tracked for a change; null when there is none.</summary>
    Task<Deal?> GetAsync(DealId id, CancellationToken cancellationToken);

    void Add(Deal deal);

    /// <summary>Stops tracking a deal whose save lost a race, so the winner can be read.</summary>
    void Forget(Deal deal);
}
