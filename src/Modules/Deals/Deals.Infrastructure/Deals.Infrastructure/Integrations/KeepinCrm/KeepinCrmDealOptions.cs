namespace Deals.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// Section "KeepinCrm", the same as the client and supplier syncs: the API key comes from Secret Manager as environment
/// variable KeepinCrm__ApiKey and is never logged. No new secret.
/// </summary>
public sealed class KeepinCrmDealOptions
{
    public const string Section = "KeepinCrm";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.keepincrm.com/v1/";

    /// <summary>Safety stop for paging through /agreements; KeepinCRM reports the real count in pagination.total_pages.</summary>
    public int AgreementMaxPages { get; set; } = 1000;

    /// <summary>
    /// Pace of the page requests: KeepinCRM allows 100 requests a minute per key, shared with the other syncs, so the
    /// import stays below it. Zero or less does not wait (tests).
    /// </summary>
    public int AgreementRequestsPerMinute { get; set; } = 80;
}
