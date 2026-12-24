using BuildingBlocks.Domain.Identifiers.People;
namespace Crm.Domain.Tasks.ValueObjects;

/// <summary>A staff member as the task shows them: Identity user id and the name at the time of the change.</summary>
public sealed record ManagerTaskPerson(UserId UserId, string Name)
{
    /// <summary>Who history names for a change no person made.</summary>
    public static ManagerTaskPerson Automatic { get; } = new(new UserId(0), "Система");
}
