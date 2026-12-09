namespace Crm.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// Section "KeepinCrm", the same as every KeepinCRM reader: the key, base URL and pace are the shared
/// KeepinCrmConnectionOptions (BuildingBlocks); this holds only the lead source's safety stop.
/// </summary>
public sealed class KeepinCrmLeadOptions
{
    public const string Section = "KeepinCrm";

    /// <summary>
    /// Safety stop for paging through /clients?q[lead_true]=true (KeepinCRM keeps leads among its clients). KeepinCRM
    /// reports the real count in pagination.total_pages.
    /// </summary>
    public int ClientMaxPages { get; set; } = 1000;
}
