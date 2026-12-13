namespace Telephony.Application.Features.Sync.Queries.GetTelephonyStatus;

/// <summary>The state of «Телефонія Binotel».</summary>
/// <param name="ApiConfigured">Key and secret are set (the task and «Слухати» work).</param>
/// <param name="WebhookConfigured">The webhook token is set (new calls come at once).</param>
/// <param name="RecentUntil">Calls are loaded up to this time; null before the first run.</param>
/// <param name="HistoryReachedAt">The history is loaded back to this time; null before the first run.</param>
public sealed record TelephonyStatusDto(
    bool ApiConfigured,
    bool WebhookConfigured,
    DateTimeOffset? RecentUntil,
    DateTimeOffset? HistoryReachedAt,
    bool HistoryComplete,
    DateTimeOffset? LastRunAt,
    string? LastError,
    int CallCount);
