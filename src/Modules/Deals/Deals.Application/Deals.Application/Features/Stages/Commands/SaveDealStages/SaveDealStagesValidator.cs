namespace Deals.Application.Features.Stages.Commands.SaveDealStages;

public sealed class SaveDealStagesValidator : AbstractValidator<SaveDealStagesCommand>
{
    public SaveDealStagesValidator()
    {
        RuleFor(x => x.Names).NotNull().WithMessage("Список етапів обов'язковий, хоча б порожній.")
            .Must(x => x is null || x.Count <= DealStage.MaxStages)
            .WithMessage($"Список може мати до {DealStage.MaxStages} етапів.");
        RuleForEach(x => x.Names).MaximumLength(DealStage.NameMaxLength)
            .WithMessage($"Назва етапу може мати до {DealStage.NameMaxLength} символів.");
    }
}
