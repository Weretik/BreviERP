namespace Deals.Application.Features.Deals.Commands.Shared;

/// <summary>The form of a deal (DEAL-002 R-04): limits of the columns, Ukrainian messages; rules between fields stay in the domain.</summary>
public sealed class DealInputValidator : AbstractValidator<DealInput>
{
    public const int CommentMaxLength = 10_000;

    public DealInputValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Угода має мати назву.")
            .MaximumLength(Deal.TitleMaxLength).WithMessage($"Назва угоди може мати до {Deal.TitleMaxLength} символів.");
        RuleFor(x => x.CustomerId).NotEqual(Guid.Empty).When(x => x.CustomerId is not null)
            .WithMessage("Невідомий клієнт.");
        RuleFor(x => x.LegalEntityId).NotEqual(Guid.Empty).When(x => x.LegalEntityId is not null)
            .WithMessage("Невідома юрособа.");
        RuleFor(x => x.ResponsibleUserId).GreaterThan(0).When(x => x.ResponsibleUserId is not null)
            .WithMessage("Невідомий відповідальний.");
        RuleFor(x => x.FunnelName).MaximumLength(Deal.NameMaxLength)
            .WithMessage($"Назва воронки може мати до {Deal.NameMaxLength} символів.");
        RuleFor(x => x.StageName).MaximumLength(Deal.NameMaxLength)
            .WithMessage($"Назва етапу може мати до {Deal.NameMaxLength} символів.");
        RuleFor(x => x.Result).MaximumLength(Deal.NameMaxLength)
            .WithMessage($"Результат може мати до {Deal.NameMaxLength} символів.");
        RuleFor(x => x.Comment).MaximumLength(CommentMaxLength)
            .WithMessage($"Коментар може мати до {CommentMaxLength} символів.");
        RuleFor(x => x.Total).GreaterThanOrEqualTo(0).WithMessage("Сума угоди не може бути від'ємною.");
        RuleFor(x => x.RetroBonus).GreaterThanOrEqualTo(0).WithMessage("Ретробонус не може бути від'ємним.");
        RuleFor(x => x.Currency).Matches("^[A-Za-z]{3}$").When(x => !string.IsNullOrWhiteSpace(x.Currency))
            .WithMessage("Валюта угоди має бути кодом із трьох латинських літер, наприклад UAH.");
        RuleFor(x => x.Lines).NotNull().WithMessage("Рядки угоди обов'язкові, хоча б порожній список.")
            .Must(x => x is null || x.Count <= Deal.MaxLines).WithMessage($"Угода може мати до {Deal.MaxLines} рядків.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(x => x.Title).NotEmpty().WithMessage("Рядок угоди має мати назву.")
                .MaximumLength(DealLine.TitleMaxLength)
                .WithMessage($"Назва рядка угоди може мати до {DealLine.TitleMaxLength} символів.");
            line.RuleFor(x => x.Sku).MaximumLength(DealLine.SkuMaxLength)
                .WithMessage($"Код товару може мати до {DealLine.SkuMaxLength} символів.");
            line.RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0)
                .WithMessage("Кількість у рядку угоди не може бути від'ємною.");
            line.RuleFor(x => x.Price).GreaterThanOrEqualTo(0).WithMessage("Ціна в рядку угоди не може бути від'ємною.");
        });
    }
}
