using Accounting.Application.Abstractions;
using Accounting.Domain.Accounts;
using Accounting.Domain.Categories;
using Accounting.Domain.Counterparties;
using Accounting.Domain.Transactions;
using Accounting.Application;
using BuildingBlocks.Domain.Identifiers.People;

namespace Accounting.Application.Features.Transactions.Shared;

/// <summary>Income or expense form as sent by the admin; cleaned and checked by the domain.</summary>
public sealed record FinanceTransactionFields(
    DateOnly Date,
    CategoryDirection Type,
    Guid AccountId,
    long AmountMinor,
    Guid CategoryId,
    FinanceCounterpartyLinkInput? Counterparty,
    string? OneoffName,
    string? Description,
    string? Comment)
{
    public DomainResult<FinanceTransactionDetails> ToDetails()
    {
        var link = FinanceCounterpartyLinkInput.LinkOf(Counterparty);
        if (link.IsFailure) return link.Error!;
        var details = FinanceTransactionDetails.Of(Date, Type, FinanceAccountId.From(AccountId), AmountMinor,
            FinanceCategoryId.From(CategoryId), link.Value, OneoffName, Description, Comment);
        return details.Map(x => x with { LegalEntityId = CustomerLegalEntityId.FromNullable(Counterparty?.LegalEntityId) });
    }

    /// <summary>The chosen account and category; <c>Missing</c> is the message when one of them is gone.</summary>
    internal async Task<(FinanceAccount Account, FinanceCategory Category, string? Missing)> LoadAsync(
        IAccountingDbContext db, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(x => x.Id == FinanceAccountId.From(AccountId), cancellationToken);
        if (account is null) return (null!, null!, AccountingMessages.AccountNotFound);
        var category = await db.Categories.FirstOrDefaultAsync(x => x.Id == FinanceCategoryId.From(CategoryId),
            cancellationToken);
        return category is null ? (account, null!, AccountingMessages.CategoryNotFound) : (account, category, null);
    }
}

public sealed class FinanceTransactionFieldsValidator : AbstractValidator<FinanceTransactionFields>
{
    public FinanceTransactionFieldsValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.AccountId).NotEmpty().WithMessage("Оберіть рахунок.");
        RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Оберіть категорію.");
        RuleFor(x => x.AmountMinor).GreaterThan(0).WithMessage("Сума має бути більшою за нуль.");
        RuleFor(x => x.Counterparty!).SetValidator(new FinanceCounterpartyLinkInputValidator()).When(x => x.Counterparty is not null);
        RuleFor(x => x.OneoffName).MaximumLength(FinanceTransactionDetails.OneoffNameMaxLength + 20);
        RuleFor(x => x.Description).MaximumLength(FinanceTransactionDetails.DescriptionMaxLength + 20);
        RuleFor(x => x.Comment).MaximumLength(FinanceTransactionDetails.CommentMaxLength + 20);
    }
}

/// <summary>
/// The counterparty picked in a form: its kind and id as text, and for a client which of its legal entities paid or was
/// paid (CP-004); a filter ignores the entity.
/// </summary>
public sealed record FinanceCounterpartyLinkInput(CounterpartyKind Kind, string Id, Guid? LegalEntityId = null)
{
    public DomainResult<CounterpartyLink> ToLink() => CounterpartyLink.Of(Kind, Id);

    /// <summary>The link of a picked counterparty, or null when none was picked.</summary>
    public static DomainResult<CounterpartyLink?> LinkOf(FinanceCounterpartyLinkInput? input)
    {
        if (input is null) return DomainResult<CounterpartyLink?>.Success(null);
        var link = input.ToLink();
        return link.IsFailure ? link.Error! : link.Value;
    }
}

public sealed class FinanceCounterpartyLinkInputValidator : AbstractValidator<FinanceCounterpartyLinkInput>
{
    public FinanceCounterpartyLinkInputValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Id).NotEmpty().MaximumLength(CounterpartyLink.IdMaxLength);
        RuleFor(x => x.LegalEntityId).Must((x, id) => id is null || id != Guid.Empty && x.Kind == CounterpartyKind.Client)
            .WithMessage("Юрособу обирають лише для клієнта.");
    }
}
