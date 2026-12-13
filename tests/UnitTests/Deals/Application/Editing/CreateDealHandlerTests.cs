using Ardalis.Result;
using BuildingBlocks.Application.Idempotency;
using Microsoft.EntityFrameworkCore;
using static UnitTests.Deals.Application.Editing.DealInputs;

namespace UnitTests.Deals.Application.Editing;

/// <summary>«Нова угода» (DEAL-002 R-01, R-02; SC-01–SC-03).</summary>
public sealed class CreateDealHandlerTests
{
    private static readonly Guid Client = Guid.Parse("0193a1b2-0000-7000-8000-0000000000aa");
    private DealsTestHarness _harness = null!;

    [SetUp]
    public void SetUp()
    {
        _harness = new DealsTestHarness();
        _harness.ActiveCustomers.Active[Client] = "ТОВ «Брев»";
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    [Test]
    public async Task A_deal_of_a_client_is_saved_with_the_sum_of_its_lines()
    {
        var result = await _harness.CreateAsync(Input(Client, total: 999m, lines: [Line(), Line("Штани", 1m, 100m)]));

        Assert.That(result.Status, Is.EqualTo(ResultStatus.Created), string.Join(' ', result.Errors));
        var card = result.Value;
        Assert.Multiple(() =>
        {
            Assert.That((card.CustomerId, card.CustomerName), Is.EqualTo(((Guid?)Client, "ТОВ «Брев»")));
            Assert.That(card.Total, Is.EqualTo(1001m), "2 × 450.50 + 100");
            Assert.That(card.Lines.Select(x => (x.Position, x.Title, x.Total)),
                Is.EqualTo(new[] { (1, "Куртка", 901m), (2, "Штани", 100m) }));
            Assert.That(card.OpenedAt, Is.EqualTo(DealsTestHarness.Now));
            Assert.That(card.KeepinCrmAgreementId, Is.Null);
            Assert.That((card.Version, card.ChangedInBrevi), Is.EqualTo((0, false)));
        });
    }

    [Test]
    public async Task Without_lines_the_typed_sum_counts() =>
        Assert.That((await _harness.CreateAsync(Input(Client, total: 1500.555m))).Value.Total, Is.EqualTo(1500.56m));

    [Test]
    public async Task A_client_is_required_and_must_be_active()
    {
        var none = await _harness.CreateAsync(Input(null));
        var unknown = await _harness.CreateAsync(Input(Guid.NewGuid()));

        Assert.Multiple(() =>
        {
            Assert.That(none.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(none.ValidationErrors.Single().ErrorMessage, Is.EqualTo("Оберіть клієнта."));
            Assert.That(unknown.Status, Is.EqualTo(ResultStatus.NotFound));
        });
        await using var db = _harness.NewContext();
        Assert.That(await db.Deals.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task A_repeat_returns_the_first_deal_and_other_data_is_a_conflict()
    {
        var requestId = Guid.NewGuid();
        var first = await _harness.CreateAsync(Input(Client), requestId);
        var repeat = await _harness.CreateAsync(Input(Client), requestId);
        var other = await _harness.CreateAsync(Input(Client, title: "Інша угода"), requestId);

        Assert.Multiple(() =>
        {
            Assert.That(first.Status, Is.EqualTo(ResultStatus.Created));
            Assert.That(repeat.Status, Is.EqualTo(ResultStatus.Ok));
            Assert.That(repeat.Value.Id, Is.EqualTo(first.Value.Id));
            Assert.That(other.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(other.Errors.Single(), Is.EqualTo(RequestKeys.ConflictMessage));
        });
        await using var db = _harness.NewContext();
        Assert.That(await db.Deals.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Without_a_request_id_two_presses_are_two_deals()
    {
        await _harness.CreateAsync(Input(Client));
        await _harness.CreateAsync(Input(Client));

        await using var db = _harness.NewContext();
        Assert.That(await db.Deals.CountAsync(), Is.EqualTo(2));
    }

    [Test]
    public async Task A_negative_price_is_refused()
    {
        var result = await _harness.CreateAsync(Input(Client, lines: [Line(price: -1m)]));

        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
    }
}
