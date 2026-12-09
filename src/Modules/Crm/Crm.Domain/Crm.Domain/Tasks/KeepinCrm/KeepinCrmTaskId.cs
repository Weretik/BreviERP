namespace Crm.Domain.Tasks.KeepinCrm;

/// <summary>The id of a KeepinCRM task: the key a repeated import matches a manager task by (TSK-002 R-04).</summary>
public readonly record struct KeepinCrmTaskId(long Value);
