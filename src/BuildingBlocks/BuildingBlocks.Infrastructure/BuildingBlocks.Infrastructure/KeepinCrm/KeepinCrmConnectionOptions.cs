namespace BuildingBlocks.Infrastructure.KeepinCrm;

/// <summary>
/// Section "KeepinCrm", shared by every KeepinCRM reader: the API key comes from Secret Manager as environment variable
/// KeepinCrm__ApiKey and is never logged. Each module keeps its own safety stops (max pages) in the same section.
/// </summary>
public sealed class KeepinCrmConnectionOptions
{
    public const string Section = "KeepinCrm";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.keepincrm.com/v1/";

    /// <summary>
    /// Pace of the page requests of one run: KeepinCRM allows 100 requests a minute per key, and
    /// <see cref="KeepinCrmReadLock"/> lets one run read at a time, so 80 keeps a margin. Zero or less does not wait (tests).
    /// </summary>
    public int RequestsPerMinute { get; set; } = 80;
}
