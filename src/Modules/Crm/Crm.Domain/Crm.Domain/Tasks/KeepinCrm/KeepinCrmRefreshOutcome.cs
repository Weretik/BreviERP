namespace Crm.Domain.Tasks.KeepinCrm;

/// <summary>What a newer KeepinCRM snapshot did to a task imported earlier (TSK-002 R-05).</summary>
public enum KeepinCrmRefreshOutcome
{
    /// <summary>The task already matches KeepinCRM: nothing written.</summary>
    Unchanged,

    /// <summary>The task took the KeepinCRM values.</summary>
    Updated,

    /// <summary>Someone changed the task in Brevi after the import: Brevi wins, KeepinCRM is ignored.</summary>
    ChangedInBrevi,
}
