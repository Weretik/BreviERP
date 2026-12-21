using Accounting.Application.Abstractions;
using Accounting.Application.Features.Journal.Shared;
using Accounting.Application.Features.Receivables.Queries.GetCustomerSettlement;
using Accounting.Application.Features.Transactions.Queries.GetFinanceTransactions;
using Accounting.Application.Features.Transactions.Shared;
using Accounting.Domain.Categories;
using Accounting.Domain.Counterparties;
using Accounting.Domain.Ledger;
using UnitTests.Accounting.Receivables;
using static UnitTests.Accounting.FinanceMovementFixture;

namespace UnitTests.Accounting.LegalEntities;

/// <summary>Which of the client's legal entities paid, and the payments of merged cards (CP-004 R-05, R-06).</summary>
public sealed class PaymentLegalEntityTests
{
    private static readonly Guid Client = Guid.Parse("0195f0a0-0000-7000-8000-000000000021");
    private static readonly Guid MergedClient = Guid.Parse("0195f0a0-0000-7000-8000-000000000022");
    private static readonly AccountingLegalEntity Product =
        new(Guid.Parse("0195f0a0-0000-7000-8000-0000000000e1"), "ТОВ «Папір Продакт»", "12345678");

    private AccountingTestHarness _harness = null!;
    private Guid _bank;
    private Guid _sales;

    [SetUp]
    public async Task SetUp()
    {
        _harness = new AccountingTestHarness();
        _harness.Parties.Clients.Add(new AccountingParty(Client.ToString("D"), "Папір-Мал", "87654321", true));
        _harness.Parties.Clients.Add(new AccountingParty(MergedClient.ToString("D"), "Папір старий", "", true));
        _harness.Parties.LegalEntities.Add((Client, Product));
        _bank = (await Account(_harness)).Id;
        _sales = (await Category(_harness, "Продажі", CategoryDirection.Income)).Id;
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    private FinanceTransactionFields Payment(Guid client, long amountMinor, Guid? entity) =>
        Fields(_bank, _sales, amountMinor, type: CategoryDirection.Income) with
        {
            Counterparty = new FinanceCounterpartyLinkInput(CounterpartyKind.Client, client.ToString("D"), entity)
        };

    [Test]
    public async Task A_payment_shows_the_entity_that_paid()
    {
        var paid = await Spend(_harness, Payment(Client, 100_00, Product.Id));

        Assert.That((paid.LegalEntity?.Name, paid.LegalEntity?.TaxCode), Is.EqualTo(("ТОВ «Папір Продакт»", "12345678")));
        Assert.That(paid.Counterparty?.Name, Is.EqualTo("Папір-Мал"));
    }

    [Test]
    public async Task An_entity_of_another_client_is_refused()
    {
        var result = await SpendResult(_harness, Payment(MergedClient, 100_00, Product.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(_harness.Fresh().Transactions.Count(), Is.Zero);
    }

    [Test]
    public async Task The_card_counts_and_lists_the_payments_of_a_merged_client_once()
    {
        await Spend(_harness, Payment(Client, 100_00, Product.Id));
        await Spend(_harness, Payment(MergedClient, 50_00, null));
        _harness.Parties.Merged.Add((MergedClient, Client));

        var settlement = await new GetCustomerSettlementHandler(_harness.Fresh(), new FakeCustomerDealTotals(), _harness.Parties)
            .Handle(new GetCustomerSettlementQuery(Client), default);
        var list = await new GetFinanceTransactionsHandler(_harness.Fresh(), _harness.Parties, _harness.Parties)
            .Handle(new GetFinanceTransactionsQuery(new FinanceTransactionFilter(LedgerScope.Current, null, null, null, null,
                null, null, null, null, null, null, IncludeVoided: false,
                Counterparty: new FinanceCounterpartyLinkInput(CounterpartyKind.Client, Client.ToString("D"))),
                FinanceJournalSort.Date, FinanceSortDirection.Desc, 1), default);

        Assert.That(settlement.Value.PaidMinor, Is.EqualTo(150_00));
        Assert.That(list.Value.Items.Select(x => x.AmountMinor), Is.EquivalentTo(new[] { 100_00L, 50_00L }));
    }
}
