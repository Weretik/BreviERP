namespace Telephony.Application.Abstractions;

/// <summary>Calls for commands, tracked; never saves on its own (the handler saves once).</summary>
public interface ICallRepository
{
    /// <summary>The calls with these Binotel ids, in one query.</summary>
    Task<IReadOnlyList<Call>> ListByBinotelIdsAsync(IReadOnlyCollection<BinotelCallId> ids,
        CancellationToken cancellationToken);

    void Add(Call call);
}
