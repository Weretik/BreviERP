namespace Deals.Domain.Stages;

/// <summary>Rules of «Етапи угод» (DEAL-003 D2); codes are stable, messages are shown as they are.</summary>
public static class DealStageErrors
{
    public static Error NameTooLong { get; } = Error.Validation("Deals.Stage.Name.TooLong",
        $"Назва етапу може мати до {DealStage.NameMaxLength} символів.", "names");

    public static Error Duplicate { get; } =
        Error.Validation("Deals.Stage.Duplicate", "Етапи не можуть повторюватися.", "names");

    public static Error TooMany { get; } = Error.Validation("Deals.Stage.TooMany",
        $"Список може мати до {DealStage.MaxStages} етапів.", "names");
}
