namespace Crm.Domain.Leads.Enums;

/// <summary>Where a lead came from first (LEAD-001 R-13).</summary>
public enum LeadSource
{
    /// <summary>The sheet «Лиды Brevi» the AI fills; every lead before 2026-12-09.</summary>
    Sheet,

    /// <summary>A KeepinCRM client with the lead flag (R-16).</summary>
    KeepinCrm,

    /// <summary>Added by a manager in the admin (R-15).</summary>
    Manual,
}
