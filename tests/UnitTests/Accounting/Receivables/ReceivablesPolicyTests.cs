using Accounting.Application.Features.Receivables.Commands.SetReceivablesStartDate;
using Accounting.Application.Features.Receivables.Queries.GetReceivablesPolicy;
using Accounting.Application.Features.Receivables.Shared;
using Accounting.Domain.Receivables;
using Ardalis.Result;

namespace UnitTests.Accounting.Receivables;

/// <summary>«Дата початку обліку боргів клієнтів» (REC-001 R-01, R-06).</summary>
public sealed class ReceivablesPolicyTests
{
    private static readonly DateOnly Start = new(2027, 1, 1);

    private static Task<Result<ReceivablesPolicyResponse>> SetAsync(AccountingTestHarness harness, DateOnly? date,
        int version) =>
        new SetReceivablesStartDateHandler(harness.Fresh(), harness.Time)
            .Handle(new SetReceivablesStartDateCommand(date, version, AccountingTestHarness.Director), default).AsTask();

    [Test]
    public async Task There_is_no_start_date_until_the_director_sets_one()
    {
        using var harness = new AccountingTestHarness();

        var policy = (await new GetReceivablesPolicyHandler(harness.Fresh())
            .Handle(new GetReceivablesPolicyQuery(), default)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(policy.StartDate, Is.Null);
            Assert.That(policy.Version, Is.Zero);
        });
    }

    [Test]
    public async Task The_director_sets_changes_and_clears_the_date_with_who_and_when()
    {
        using var harness = new AccountingTestHarness();

        var set = (await SetAsync(harness, Start, 0)).Value;
        var again = (await SetAsync(harness, Start, set.Version)).Value;
        var cleared = (await SetAsync(harness, null, again.Version)).Value;
        var read = (await new GetReceivablesPolicyHandler(harness.Fresh())
            .Handle(new GetReceivablesPolicyQuery(), default)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(set.StartDate, Is.EqualTo(Start));
            Assert.That(set.ChangedBy, Is.EqualTo(AccountingTestHarness.Director));
            Assert.That(set.ChangedAt, Is.EqualTo(harness.Time.GetUtcNow()));
            Assert.That(again.Version, Is.EqualTo(set.Version), "the same date changes nothing");
            Assert.That(cleared.StartDate, Is.Null);
            Assert.That(read.Version, Is.EqualTo(cleared.Version));
        });
    }

    [Test]
    public async Task A_stale_version_is_a_conflict()
    {
        using var harness = new AccountingTestHarness();
        await SetAsync(harness, Start, 0);

        var twiceNew = await SetAsync(harness, Start.AddDays(1), 0);

        Assert.That(twiceNew.Status, Is.EqualTo(ResultStatus.Conflict));
    }

    [Test]
    public void A_date_outside_the_allowed_years_is_refused()
    {
        var policy = ReceivablesPolicy.Create(null, "a@b.c", DateTimeOffset.UnixEpoch).Value;

        Assert.Multiple(() =>
        {
            Assert.That(policy.SetStartDate(new DateOnly(2019, 12, 31), "a@b.c", DateTimeOffset.UnixEpoch).IsFailure,
                Is.True);
            Assert.That(ReceivablesPolicy.Create(new DateOnly(2101, 1, 1), "a@b.c", DateTimeOffset.UnixEpoch).IsFailure,
                Is.True);
        });
    }

    [Test]
    public void The_validator_needs_who_and_a_version()
    {
        var validator = new SetReceivablesStartDateValidator();

        Assert.Multiple(() =>
        {
            Assert.That(validator.Validate(new SetReceivablesStartDateCommand(Start, 0, "a@b.c")).IsValid, Is.True);
            Assert.That(validator.Validate(new SetReceivablesStartDateCommand(Start, -1, "a@b.c")).IsValid, Is.False);
            Assert.That(validator.Validate(new SetReceivablesStartDateCommand(Start, 0, "")).IsValid, Is.False);
        });
    }
}
