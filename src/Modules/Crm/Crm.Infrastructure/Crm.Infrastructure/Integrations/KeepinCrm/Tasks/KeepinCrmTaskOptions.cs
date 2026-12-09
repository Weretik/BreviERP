namespace Crm.Infrastructure.Integrations.KeepinCrm.Tasks;

/// <summary>
/// Section "KeepinCrm", the same as the client sync and the deal import: the API key comes from Secret Manager as
/// environment variable KeepinCrm__ApiKey and is never logged (TSK-002 D6). No new secret.
/// </summary>
public sealed class KeepinCrmTaskOptions
{
    public const string Section = "KeepinCrm";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.keepincrm.com/v1/";

    /// <summary>Safety stop for paging through /tasks; KeepinCRM reports the real count in pagination.total_pages.</summary>
    public int TaskMaxPages { get; set; } = 1000;

    /// <summary>
    /// Pace of the page requests: KeepinCRM allows 100 requests a minute per key, shared with the other syncs, so the
    /// import stays below it. Zero or less does not wait (tests).
    /// </summary>
    public int TaskRequestsPerMinute { get; set; } = 80;
}
