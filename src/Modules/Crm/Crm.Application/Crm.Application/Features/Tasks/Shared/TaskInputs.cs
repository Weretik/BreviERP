namespace Crm.Application.Features.Tasks.Shared;

/// <summary>The side panel of Director or Admin. <paramref name="Version"/> is 0 for a new task.</summary>
/// <param name="LeadId">The lead the task is about; without it an edited task keeps the lead it has.</param>
/// <param name="ClearLead">True takes the lead away from an edited task; `LeadId` is then ignored.</param>
public sealed record SaveTaskInput(
    int Version,
    string Title,
    string? Description,
    int AssigneeUserId,
    DateTimeOffset DueAt,
    bool IsUrgent,
    Guid? CustomerPublicId,
    IReadOnlyList<TaskStepInput>? Steps,
    long? LeadId = null,
    bool ClearLead = false);

public sealed record TaskStepInput(string Text, bool IsDone);
