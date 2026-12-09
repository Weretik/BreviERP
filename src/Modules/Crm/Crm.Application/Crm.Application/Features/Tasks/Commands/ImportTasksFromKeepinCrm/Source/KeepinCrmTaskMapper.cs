using Crm.Domain.Tasks;
using Crm.Domain.Tasks.KeepinCrm;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

/// <summary>
/// A KeepinCRM task in Brevi's words (TSK-002 R-02): text is cut to the column limits so no task is lost for a long
/// title; a missing title becomes «Завдання KeepinCRM #id»; the deal goes to the description as «Угода: …»; the due
/// time is <c>deadline_at</c>, else <c>created_at</c>, else now.
/// </summary>
public static class KeepinCrmTaskMapper
{
    public static ManagerTaskKeepinCard Map(KeepinCrmTask task, ManagerTaskPerson assignee, ManagerTaskPerson author,
        KeepinCrmTaskLink? link, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(task);
        var lines = new[] { Clean(task.Comment), Clean(task.DealTitle) is { } deal ? $"Угода: {deal}" : null }
            .OfType<string>().ToArray();
        return new ManagerTaskKeepinCard(
            new KeepinCrmTaskId(task.Id),
            Cut(Clean(task.Title), ManagerTaskLimits.TitleMaxLength) ?? $"Завдання KeepinCRM #{task.Id}",
            Cut(lines.Length == 0 ? null : string.Join('\n', lines), ManagerTaskLimits.DescriptionMaxLength),
            assignee,
            author,
            (task.DeadlineAt ?? task.CreatedAt ?? now).ToUniversalTime(),
            task.IsImportant,
            task.CompletedAt?.ToUniversalTime(),
            link?.CustomerPublicId,
            Cut(Clean(link?.CustomerName), ManagerTaskLimits.NameMaxLength),
            link?.LeadId);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Cut(string? value, int max) => value is null || value.Length <= max ? value : value[..max].TrimEnd();
}
