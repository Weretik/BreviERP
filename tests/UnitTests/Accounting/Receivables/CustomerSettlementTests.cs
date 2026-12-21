using Accounting.Application.Abstractions;
using Accounting.Application.Features.Receivables.Commands.SetCustomerOpeningBalance;
using Accounting.Application.Features.Receivables.Commands.SetReceivablesStartDate;
using Accounting.Application.Features.Receivables.Queries.GetCustomerSettlement;
using Accounting.Application.Features.Transactions.Shared;
using Accounting.Domain.Categories;
using Accounting.Domain.Counterparties;
using static UnitTests.Accounting.FinanceMovementFixture;

namespace UnitTests.Accounting.Receivables;

/// <summary>«Взаєморозрахунки» of a client card from the start date (REC-001 SC-01–SC-06).</summary>
public sealed class CustomerSettlementTests
{
    private static readonly Guid Client = Guid.Parse("0195f0a0-0000-7000-8000-000000000021");
    private static readonly DateOnly Start = new(2026, 10, 10);

    private AccountingTestHarness _harness = null!;
    private readonly FakeCustomerDealTotals _deals = new();
    private Guid _bank;
    private Guid _sales;
    private Guid _refunds;

    [SetUp]
    public async Task SetUp()
    {
        _harness = new AccountingTestHarness();
        _harness.Parties.Clients.Add(new AccountingParty(Client.ToString("D"), "ТОВ Клієнт", "12345678", true));
        _bank = (await Account(_harness)).Id;
        _sales = (await Category(_harness, "Продажі", CategoryDirection.Income)).Id;
        _refunds = (await Category(_harness, "Повернення клієнтам")).Id;
        _deals.Deals.Clear();
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    private async Task PayAsync(long amountMinor, DateOnly date, CategoryDirection type = CategoryDirection.Income) =>
        await Spend(_harness, Fields(_bank, type == CategoryDirection.Income ? _sales : _refunds, amountMinor, date, type)
            with { Counterparty = new FinanceCounterpartyLinkInput(CounterpartyKind.Client, Client.ToString("D")) });

    private async Task StartOnAsync(DateOnly date) =>
        await new SetReceivablesStartDateHandler(_harness.Fresh(), _harness.Time)
            .Handle(new SetReceivablesStartDateCommand(date, 0, AccountingTestHarness.Director), default);

    private async Task OpeningAsync(long amountMinor) =>
        await new SetCustomerOpeningBalanceHandler(_harness.Fresh(), _harness.Parties, _harness.Time)
            .Handle(new SetCustomerOpeningBalanceCommand(Client, amountMinor, null, 0, AccountingTestHarness.Director),
                default);

    private async Task<CustomerSettlementResponse> SettlementAsync()
    {
        var result = await new GetCustomerSettlementHandler(_harness.Fresh(), _deals, _harness.Parties)
            .Handle(new GetCustomerSettlementQuery(Client), default);
        Assert.That(result.IsSuccess, Is.True);
        return result.Value;
    }

    [Test]
    public async Task SC01_an_old_deal_is_left_out_and_shown_apart()
    {
        await StartOnAsync(Start);
        _deals.Deals.Add((Client, new DateOnly(2026, 9, 1), 12_628.50m, false));

        var settlement = await SettlementAsync();

        Assert.Multiple(() =>
        {
            Assert.That(settlement.StartDate, Is.EqualTo(Start));
            Assert.That(settlement.RemainderMinor, Is.Zero);
            Assert.That(settlement.DealCount, Is.Zero);
            Assert.That(settlement.LeftOutDealCount, Is.EqualTo(1));
            Assert.That(settlement.LeftOutDealsMinor, Is.EqualTo(12_628_50));
        });
    }

    [Test]
    public async Task SC02_the_start_day_counts_and_a_payment_the_day_before_does_not()
    {
        await StartOnAsync(Start);
        _deals.Deals.Add((Client, Start, 1_000m, false));
        await PayAsync(400_00, Start.AddDays(-1));
        await PayAsync(300_00, Start);

        var settlement = await SettlementAsync();

        Assert.Multiple(() =>
        {
            Assert.That(settlement.DealsMinor, Is.EqualTo(1_000_00));
            Assert.That(settlement.PaidMinor, Is.EqualTo(300_00));
            Assert.That(settlement.RemainderMinor, Is.EqualTo(700_00));
        });
    }

    [Test]
    public async Task SC03_a_failed_deal_never_counts()
    {
        _deals.Deals.Add((Client, Start, 500m, true));

        Assert.That((await SettlementAsync()).DealCount, Is.Zero);
    }

    [Test]
    public async Task SC04_the_opening_balance_adds_to_new_deals_and_payments()
    {
        await StartOnAsync(Start);
        await OpeningAsync(5_000_00);
        _deals.Deals.Add((Client, Start.AddDays(2), 3_000m, false));
        await PayAsync(1_200_00, Start.AddDays(3));
        await PayAsync(200_00, Start.AddDays(4), CategoryDirection.Expense);

        var settlement = await SettlementAsync();

        Assert.Multiple(() =>
        {
            Assert.That(settlement.OpeningBalance.AmountMinor, Is.EqualTo(5_000_00));
            Assert.That(settlement.PaidMinor, Is.EqualTo(1_000_00), "a refund takes the payment back");
            Assert.That(settlement.RemainderMinor, Is.EqualTo(7_000_00));
        });
    }

    [Test]
    public async Task SC05_a_negative_opening_balance_is_an_overpayment()
    {
        await StartOnAsync(Start);
        await OpeningAsync(-2_000_00);

        Assert.That((await SettlementAsync()).RemainderMinor, Is.EqualTo(-2_000_00));
    }

    [Test]
    public async Task SC06_without_a_start_date_everything_counts_but_the_opening_balance()
    {
        await OpeningAsync(5_000_00);
        _deals.Deals.Add((Client, new DateOnly(2025, 1, 1), 1_000m, false));
        await PayAsync(100_00, new DateOnly(2026, 10, 2));

        var settlement = await SettlementAsync();

        Assert.Multiple(() =>
        {
            Assert.That(settlement.StartDate, Is.Null);
            Assert.That(settlement.OpeningBalance.AmountMinor, Is.EqualTo(5_000_00), "shown, so it can be edited");
            Assert.That(settlement.RemainderMinor, Is.EqualTo(900_00), "but not counted");
        });
    }
}
