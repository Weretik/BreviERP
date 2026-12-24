namespace Crm.Domain.Tasks.Enums;

/// <summary>Kinds of «Історія змін» rows; the Admin turns them into Ukrainian text.</summary>
public enum ManagerTaskEventKind
{
    Created,
    Edited,
    Reassigned,
    DueChanged,
    StatusChanged,
    UrgentChanged,
    StepChecked,
    StepUnchecked,

    /// <summary>A task without a client was linked to the client its company name means (CARD-001).</summary>
    CustomerLinked,
}
