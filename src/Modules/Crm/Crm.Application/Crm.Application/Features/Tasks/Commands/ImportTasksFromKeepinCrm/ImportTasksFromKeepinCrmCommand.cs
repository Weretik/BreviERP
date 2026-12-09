namespace Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm;

/// <summary>
/// «Оновити з KeepinCRM» on «Завдання менеджерам» (TSK-002): reads every KeepinCRM task and adds or refreshes the
/// manager tasks, matched by the KeepinCRM task id. <paramref name="UserId"/> is who pressed the button: the assignee
/// and author when KeepinCRM names nobody Brevi knows. Temporary: removed with KeepinCRM.
/// </summary>
public sealed record ImportTasksFromKeepinCrmCommand(int UserId) : ICommand<Result<ImportTasksFromKeepinCrmResponse>>;
