using System.Text;
using Accounting.Application.Abstractions;
using Accounting.Application.Features.Statements.Commands.BookBankStatement;
using Accounting.Application.Features.Statements.Commands.UpdateBankLine;
using Accounting.Application.Features.Statements.Commands.UploadBankStatement;
using Accounting.Application.Features.Statements.Queries.GetBankStatement;
using Accounting.Application.Features.Statements.Shared.Responses;
using Accounting.Application.Features.Transactions.Shared;
using Accounting.Domain.Counterparties;
using Accounting.Domain.Statements.Enums;
using Accounting.Infrastructure.Integrations.BankStatementFiles;
using Ardalis.Result;
using static UnitTests.Accounting.FinanceMovementFixture;

namespace UnitTests.Accounting.LegalEntities;

/// <summary>A bank line knows the payer's legal entity by its ЄДРПОУ and asks when two cards have it (CP-004 R-04, R-05).</summary>
public sealed class BankLineLegalEntityTests
{
    private const string Code = "12345678";
    private static readonly Guid Client = Guid.Parse("0195f0a0-0000-7000-8000-000000000021");
    private static readonly Guid Duplicate = Guid.Parse("0195f0a0-0000-7000-8000-000000000022");
    private static readonly AccountingLegalEntity Product =
        new(Guid.Parse("0195f0a0-0000-7000-8000-0000000000e1"), "ТОВ «Папір Продакт»", Code);

    private AccountingTestHarness _harness = null!;
    private Guid _bank;

    [SetUp]
    public async Task SetUp()
    {
        _harness = new AccountingTestHarness();
        _harness.Parties.Clients.Add(new AccountingParty(Client.ToString("D"), "Папір-Мал", Code, true, LegalEntity: Product));
        _harness.Parties.LegalEntities.Add((Client, Product));
        _bank = (await Account(_harness)).Id;
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    [Test]
    public async Task A_payment_of_the_second_entity_goes_to_the_common_card_with_its_entity()
    {
        var statement = await UploadAsync();
        var line = await LineAsync(statement.Id);

        var booked = await BookAsync(statement);
        var operation = _harness.Fresh().Transactions.Single();

        Assert.Multiple(() =>
        {
            Assert.That(line.Counterparty?.Name, Is.EqualTo("Папір-Мал"));
            Assert.That(line.LegalEntity?.Name, Is.EqualTo("ТОВ «Папір Продакт»"));
            Assert.That(booked.TransactionCount, Is.EqualTo(1));
            Assert.That(operation.CounterpartyId, Is.EqualTo(Client.ToString("D")));
            Assert.That(operation.LegalEntity?.TaxCode, Is.EqualTo(Code));
        });
    }

    [Test]
    public async Task A_code_of_two_cards_is_never_linked_by_itself()
    {
        _harness.Parties.Clients.Add(new AccountingParty(Duplicate.ToString("D"), "Папір Продакт", Code, true));
        var statement = await UploadAsync();
        var line = await LineAsync(statement.Id);
        var refused = await TryBookAsync(statement);

        Assert.Multiple(() =>
        {
            Assert.That(line.State, Is.EqualTo(BankLineState.AmbiguousClient));
            Assert.That(line.Counterparty, Is.Null);
            Assert.That(refused.IsSuccess, Is.False, "a person must choose the client first");
            Assert.That(_harness.Fresh().Transactions.Count(), Is.Zero);
        });

        await using var db = _harness.Fresh();
        var chosen = await new UpdateBankLineHandler(db, _harness.Parties, _harness.Parties).Handle(
            new UpdateBankLineCommand(statement.Id, line.Id, null,
                new FinanceCounterpartyLinkInput(CounterpartyKind.Client, Client.ToString("D"), Product.Id), null, null, null,
                false), default);

        Assert.That(chosen.Value.LegalEntity?.Id, Is.EqualTo(Product.Id));
        Assert.That(chosen.Value.State, Is.EqualTo(BankLineState.NeedsCategory));
        Assert.That((await TryBookAsync(statement)).IsSuccess, Is.True);
    }

    private async Task<BankStatementResponse> UploadAsync()
    {
        const string csv = "Номер;Дата проводки;Сума;Валюта;Призначення платежу;ЄДРПОУ;Назва контрагента;Рахунок контрагента;Референс\r\n"
            + "4858;14.10.2026;12000,00;UAH;Оплата за спецодяг;" + Code + ";ТОВ ПАПІР ПРОДАКТ;UA903005280000026000000000011;REF1";
        return (await new UploadBankStatementHandler(_harness.Fresh(), new BankStatementFileReader(), _harness.Parties,
                _harness.Parties, _harness.Time)
            .Handle(new UploadBankStatementCommand(_bank, new MemoryStream(Encoding.UTF8.GetBytes(csv)), "виписка.csv",
                AccountingTestHarness.Director), default)).Value;
    }

    private async Task<BankStatementLineResponse> LineAsync(Guid statement) =>
        (await new GetBankStatementHandler(_harness.Fresh()).Handle(new GetBankStatementQuery(statement, null, 1), default))
        .Value.Lines.Single();

    private async Task<BankStatementResponse> BookAsync(BankStatementResponse statement) => (await TryBookAsync(statement)).Value;

    private async Task<Result<BankStatementResponse>> TryBookAsync(BankStatementResponse statement) =>
        await new BookBankStatementHandler(_harness.Fresh(), _harness.Parties, _harness.Parties, _harness.Time)
            .Handle(new BookBankStatementCommand(statement.Id, statement.Version, AccountingTestHarness.Director), default);
}
