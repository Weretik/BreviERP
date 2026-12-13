namespace Telephony.Application.Abstractions.Binotel;

/// <summary>Binotel's REST API (TEL-001 R-05): call lists of at most 24 hours and recording links.</summary>
public interface IBinotelApi
{
    /// <summary>Every call that started from <paramref name="from"/> up to <paramref name="to"/> (≤ 24 hours).</summary>
    Task<BinotelCallsRead> ListCallsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    /// <summary>A fresh link to the recording of the call; Binotel's links expire, so they are never stored (D5).</summary>
    Task<BinotelRecordingRead> GetRecordingAsync(BinotelCallId id, CancellationToken cancellationToken);
}
