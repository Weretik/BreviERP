namespace Telephony.Application.Abstractions;

/// <summary>Internal number mappings for commands, tracked; never saves on its own.</summary>
public interface IInternalLineRepository
{
    Task<InternalLine?> FindAsync(InternalLineId id, CancellationToken cancellationToken);

    Task<bool> NumberTakenAsync(string number, CancellationToken cancellationToken);

    void Add(InternalLine line);

    void Remove(InternalLine line);
}
