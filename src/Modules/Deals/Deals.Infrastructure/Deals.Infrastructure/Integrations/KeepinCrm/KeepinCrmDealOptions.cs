namespace Deals.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// Section "KeepinCrm", the same as every KeepinCRM reader: the key, base URL and pace are the shared
/// KeepinCrmConnectionOptions (BuildingBlocks); this holds only the deal import's safety stop.
/// </summary>
public sealed class KeepinCrmDealOptions
{
    public const string Section = "KeepinCrm";

    /// <summary>Safety stop for paging through /agreements; KeepinCRM reports the real count in pagination.total_pages.</summary>
    public int AgreementMaxPages { get; set; } = 1000;
}
