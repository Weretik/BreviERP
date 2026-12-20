using Accounting.Application.Abstractions;
using Accounting.Application.Features.Receivables.Commands.SetCustomerOpeningBalance;
using Accounting.Application.Features.Receivables.Shared;
using Accounting.Domain.Receivables;
using Ardalis.Result;

namespace UnitTests.Accounting.Receivables;

/// <summary>«Початковий залишок» of a client (REC-001 R-04, R-06).</summary>
public sealed class CustomerOpeningBalanceTests
{
    private static readonly Guid Client = Guid.Parse("0195f0a0-0000-7000-8000-000000000011");

    private static AccountingTestHarness NewHarness()
    {
        var harness = new AccountingTestHarness();
        harness.Parties.Clients.Add(new AccountingParty(Client.ToString("D"), "ТОВ Клієнт", "12345678", true));
        return harness;
    }

    private static Task<Result<CustomerOpeningBalanceResponse>> SetAsync(AccountingTestHarness harness, long amount,
        int version, string? comment = null, Guid? client = null) =>
        new SetCustomerOpeningBalanceHandler(harness.Fresh(), harness.Parties, harness.Time)
            .Handle(new SetCustomerOpeningBalanceCommand(client ?? Client, amount, comment, version,
                AccountingTestHarness.Director), default).AsTask();

    [Test]
    public async Task The_director_enters_changes_and_removes_a_balance()
    {
        using var harness = NewHarness();

        var entered = (await SetAsync(harness, 5_000_00, 0, " борг за 2026 ")).Value;
        var same = (await SetAsync(harness, 5_000_00, entered.Version, "борг за 2026")).Value;
        var changed = (await SetAsync(harness, -2_000_00, same.Version)).Value;
        var removed = (await SetAsync(harness, 0, changed.Version)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(entered.AmountMinor, Is.EqualTo(5_000_00));
            Assert.That(entered.Comment, Is.EqualTo("борг за 2026"));
            Assert.That(entered.EnteredBy, Is.EqualTo(AccountingTestHarness.Director));
            Assert.That(same.Version, Is.EqualTo(entered.Version), "the same value changes nothing");
            Assert.That(changed.AmountMinor, Is.EqualTo(-2_000_00), "negative: Brevi owes the client");
            Assert.That(removed.AmountMinor, Is.Zero);
            Assert.That(removed.Version, Is.Zero);
            Assert.That(harness.Fresh().CustomerOpeningBalances.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task A_stale_version_is_a_conflict_and_an_unknown_client_is_not_found()
    {
        using var harness = NewHarness();
        await SetAsync(harness, 1_00, 0);

        var stale = await SetAsync(harness, 2_00, 0);
        var unknown = await SetAsync(harness, 1_00, 0, client: Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(stale.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(unknown.Status, Is.EqualTo(ResultStatus.NotFound));
        });
    }

    [Test]
    public void The_root_refuses_zero_a_huge_amount_and_a_long_comment()
    {
        var now = DateTimeOffset.UnixEpoch;

        Assert.Multiple(() =>
        {
            Assert.That(CustomerOpeningBalance.Create(Client, 0, null, "a@b.c", now).IsFailure, Is.True);
            Assert.That(CustomerOpeningBalance.Create(Client, long.MaxValue, null, "a@b.c", now).IsFailure, Is.True);
            Assert.That(CustomerOpeningBalance.Create(Client, 1, new string('я', 501), "a@b.c", now).IsFailure,
                Is.True);
            Assert.That(CustomerOpeningBalance.Create(Client, 1, null, "a@b.c", now).Value.Change(0, null, "a@b.c", now)
                .IsFailure, Is.True, "zero removes the record in the handler, never in the root");
        });
    }

    [Test]
    public void The_validator_checks_the_client_comment_and_version()
    {
        var validator = new SetCustomerOpeningBalanceValidator();
        var valid = new SetCustomerOpeningBalanceCommand(Client, 1_00, null, 0, "a@b.c");

        Assert.Multiple(() =>
        {
            Assert.That(validator.Validate(valid).IsValid, Is.True);
            Assert.That(validator.Validate(valid with { CustomerId = Guid.Empty }).IsValid, Is.False);
            Assert.That(validator.Validate(valid with { Comment = new string('я', 501) }).IsValid, Is.False);
            Assert.That(validator.Validate(valid with { Version = -1 }).IsValid, Is.False);
        });
    }
}
