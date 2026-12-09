namespace Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm;

/// <summary>What one import did (TSK-002 R-07).</summary>
/// <param name="Received">Tasks KeepinCRM returned (each id once), old completed ones too.</param>
/// <param name="Added">New manager tasks.</param>
/// <param name="Updated">Imported tasks that took newer KeepinCRM values.</param>
/// <param name="Unchanged">Imported tasks already the same as in KeepinCRM: not touched.</param>
/// <param name="ChangedInBrevi">Imported tasks someone changed in Brevi since: Brevi wins, KeepinCRM is ignored.</param>
/// <param name="OldCompletedSkipped">Tasks completed more than 90 days ago: not imported.</param>
/// <param name="AssigneeNotFound">Imported tasks whose KeepinCRM responsible is no Brevi manager: given to whoever pressed the button.</param>
/// <param name="LinkedToCustomer">Imported tasks linked to a client of «Клієнти».</param>
/// <param name="LinkedToLead">Imported tasks linked to a lead.</param>
/// <param name="Skipped">KeepinCRM tasks Brevi refused, each «#id: reason»; the rest of the import is still saved.</param>
public sealed record ImportTasksFromKeepinCrmResponse(
    int Received,
    int Added,
    int Updated,
    int Unchanged,
    int ChangedInBrevi,
    int OldCompletedSkipped,
    int AssigneeNotFound,
    int LinkedToCustomer,
    int LinkedToLead,
    IReadOnlyList<string> Skipped);
