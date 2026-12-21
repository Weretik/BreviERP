using Accounting.Application.Abstractions;
using Accounting.Domain.Categories;
using Accounting.Domain.Statements;
using Accounting.Application;
using Accounting.Application.Features.Counterparties.Shared;
using Accounting.Application.Features.Lookup.Shared;
using Accounting.Application.Features.Statements.Shared;
using Accounting.Application.Features.Transactions.Shared;
using Accounting.Domain.Statements.ValueObjects;
using Accounting.Application.Features.Statements.Shared.Responses;
using BuildingBlocks.Application;

namespace Accounting.Application.Features.Statements.Commands.UpdateBankLine;

public sealed class UpdateBankLineHandler(IAccountingDbContext db, IAccountingCustomerReader customers,
    IAccountingSupplierReader suppliers)
    : ICommandHandler<UpdateBankLineCommand, Result<BankStatementLineResponse>>
{
    public async ValueTask<Result<BankStatementLineResponse>> Handle(UpdateBankLineCommand command,
        CancellationToken cancellationToken)
    {
        var statementId = BankStatementId.From(command.StatementId);
        var lineId = BankStatementLineId.From(command.LineId);
        var statement = await db.BankStatements.Include(x => x.Lines.Where(line => line.Id == lineId))
            .FirstOrDefaultAsync(x => x.Id == statementId, cancellationToken);
        if (statement is null) return Result.NotFound(StatementMessages.NotFound);
        if (statement.CheckPreview() is { IsFailure: true } booked) return booked.Error!.ToResult<BankStatementLineResponse>();

        FinanceCategory? category = null;
        if (command.CategoryId is { } categoryId)
        {
            var id = FinanceCategoryId.From(categoryId);
            category = await db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (category is null) return Result.NotFound(AccountingMessages.CategoryNotFound);
        }

        var readers = new CounterpartyReaders(db, customers, suppliers);
        var link = FinanceCounterpartyLinkInput.LinkOf(command.Counterparty);
        if (link.IsFailure) return link.Error!.ToResult<BankStatementLineResponse>();
        var (counterparty, gone) = await CounterpartyStates.ResolveAsync(readers, link.Value, cancellationToken);
        if (gone is not null) return Result.NotFound(gone);
        var saved = statement.Lines.FirstOrDefault(x => x.Id == lineId);
        var chosen = await CounterpartyLegalEntities.ChooseAsync(readers, counterparty, command.Counterparty?.LegalEntityId, saved?.Counterparty, saved?.LegalEntity,
            cancellationToken);
        if (chosen.IsFailure) return chosen.Error!.ToResult<BankStatementLineResponse>();
        counterparty = chosen.Value;

        var edited = statement.EditLine(lineId, category, counterparty, command.OneoffName, command.Description,
            command.Comment, command.Excluded);
        if (edited.IsFailure) return edited.Error!.ToResult<BankStatementLineResponse>();
        var line = edited.Value;
        await db.SaveChangesAsync(cancellationToken);
        var names = await FinanceNames.LoadAsync(db, cancellationToken);
        return Result.Success(BankStatementLineResponse.From(line, names));
    }
}
