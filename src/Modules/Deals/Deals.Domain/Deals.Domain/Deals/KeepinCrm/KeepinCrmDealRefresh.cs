namespace Deals.Domain.Deals.KeepinCrm;

/// <summary>What a newer KeepinCRM snapshot did to a deal (DEAL-001 R-04, DEAL-002 R-05, DEAL-003 R-07).</summary>
public enum KeepinCrmDealRefresh
{
    Unchanged,
    Updated,

    /// <summary>The deal was changed in Brevi after the import: the snapshot is not applied.</summary>
    ChangedInBrevi,

    /// <summary>The deal was deleted in Brevi: it stays deleted.</summary>
    DeletedInBrevi
}
