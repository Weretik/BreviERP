using BuildingBlocks.Domain.Entity;

namespace Telephony.Domain.Sync;

/// <summary>
/// Where the background task «Дзвінки Binotel» stopped (TEL-001 D4, R-04): the recent period moves forward up to now,
/// the history moves backward window by window until 180 empty days in a row or the floor date. One row; the task plans
/// windows from it and moves it only over the windows it has read.
/// </summary>
public sealed class CallSync : IAggregateRoot
{
    public const int EmptyDaysToStop = 180;
    public const int LastErrorMaxLength = 500;

    /// <summary>Binotel gives at most 24 hours per call list; one second less keeps every window inside it.</summary>
    public static readonly TimeSpan MaxWindow = TimeSpan.FromHours(24) - TimeSpan.FromSeconds(1);

    /// <summary>The recent period is read again from this long before where it stopped: late or lost calls.</summary>
    public static readonly TimeSpan RecentOverlap = TimeSpan.FromHours(2);

    /// <summary>No history is read before this date.</summary>
    public static readonly DateTimeOffset HistoryFloor = new(2010, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private CallSync()
    {
    }

    private CallSync(DateTimeOffset now)
    {
        Id = CallSyncId.Single;
        RecentUntil = now;
        HistoryCursor = now;
    }

    public CallSyncId Id { get; private set; }

    /// <summary>Calls are loaded up to this time.</summary>
    public DateTimeOffset RecentUntil { get; private set; }

    /// <summary>The history is loaded back to this time.</summary>
    public DateTimeOffset HistoryCursor { get; private set; }

    public DateTimeOffset? HistoryCompletedAt { get; private set; }

    /// <summary>History windows without a call, one after another, ending at <see cref="HistoryCursor"/>.</summary>
    public int EmptyDaysInRow { get; private set; }

    public DateTimeOffset? LastRunAt { get; private set; }
    public string? LastError { get; private set; }
    public int Version { get; private set; }

    public bool IsHistoryComplete => HistoryCompletedAt is not null;

    /// <summary>The first run: both cursors start now.</summary>
    public static CallSync Start(DateTimeOffset now) => new(now);

    /// <summary>
    /// Up to <paramref name="max"/> windows in reading order: the recent period first (from <see cref="RecentOverlap"/>
    /// before <see cref="RecentUntil"/> up to now), then the history backward while it is not complete.
    /// </summary>
    public IReadOnlyList<CallWindow> Plan(DateTimeOffset now, int max)
    {
        var windows = new List<CallWindow>();
        var from = RecentUntil - RecentOverlap;
        while (windows.Count < max && from < now)
        {
            var to = Min(from + MaxWindow, now);
            windows.Add(new CallWindow(from, to, CallWindowKind.Recent));
            from = to;
        }

        var end = HistoryCursor;
        while (!IsHistoryComplete && windows.Count < max && end > HistoryFloor)
        {
            var start = Max(end - MaxWindow, HistoryFloor);
            windows.Add(new CallWindow(start, end, CallWindowKind.History));
            end = start;
        }

        return windows;
    }

    /// <summary>
    /// Moves a cursor over a window that was read with <paramref name="calls"/> calls. History completes after
    /// <see cref="EmptyDaysToStop"/> empty windows in a row or at <see cref="HistoryFloor"/>.
    /// </summary>
    public void Complete(CallWindow window, int calls, DateTimeOffset now)
    {
        if (window.Kind == CallWindowKind.Recent)
        {
            if (window.To > RecentUntil) RecentUntil = window.To;
            return;
        }

        if (IsHistoryComplete || window.From >= HistoryCursor) return;
        HistoryCursor = window.From;
        EmptyDaysInRow = calls == 0 ? EmptyDaysInRow + 1 : 0;
        if (EmptyDaysInRow >= EmptyDaysToStop || HistoryCursor <= HistoryFloor) HistoryCompletedAt = now;
    }

    /// <summary>The end of one step: when it ran and its error, or none.</summary>
    public void Finish(DateTimeOffset now, string? error)
    {
        LastRunAt = now;
        var text = string.IsNullOrWhiteSpace(error) ? null : error.Trim();
        LastError = text is { Length: > LastErrorMaxLength } ? text[..LastErrorMaxLength] : text;
        Version++;
    }

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;

    private static DateTimeOffset Max(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;
}
