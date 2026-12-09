namespace Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

/// <summary>
/// A KeepinCRM task as the import reads it (TSK-002 R-02). Every field but the id may be missing.
/// <paramref name="ClientId"/> is a KeepinCRM client id, which may be a client or a lead; <paramref name="DealTitle"/> is
/// the title of its agreement («угода»).
/// </summary>
public sealed record KeepinCrmTask(
    long Id,
    string? Title,
    string? Comment,
    bool IsImportant,
    DateTimeOffset? DeadlineAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CreatedAt,
    long? ClientId,
    string? DealTitle,
    KeepinCrmPerson? Responsible,
    KeepinCrmPerson? Creator);

/// <summary>A KeepinCRM user as a task names him: <c>main_responsible</c> or <c>creator</c>.</summary>
public sealed record KeepinCrmPerson(string? Name, string? Email);
