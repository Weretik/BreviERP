namespace Deals.Application.Abstractions;

/// <summary>Deals with their lines for commands; never saves on its own (the handler saves once).</summary>
public interface IDealRepository
{
    /// <summary>The deals imported from these KeepinCRM agreements, with lines, in one query.</summary>
    Task<IReadOnlyList<Deal>> ListByKeepinCrmAgreementIdsAsync(IReadOnlyCollection<KeepinCrmAgreementId> ids,
        CancellationToken cancellationToken);

    void Add(Deal deal);
}
