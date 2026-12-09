namespace Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

/// <summary>Every KeepinCRM task, or why KeepinCRM could not be read (a Ukrainian message for the admin).</summary>
public sealed record KeepinCrmTasksResult(IReadOnlyList<KeepinCrmTask> Tasks, string? Failure)
{
    public bool IsAvailable => Failure is null;

    public static KeepinCrmTasksResult Success(IReadOnlyList<KeepinCrmTask> tasks) => new(tasks, null);

    public static KeepinCrmTasksResult Unavailable(string message) => new([], message);
}
