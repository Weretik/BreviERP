using Ardalis.Result;
using Deals.Application.Features.Deals.Queries.GetDeal;
using Deals.Application.Features.Deals.Queries.GetDealLinks;
using Deals.Application.Features.Deals.Queries.GetDeals;
using Deals.Contracts.Links;
using Microsoft.EntityFrameworkCore;
using static UnitTests.Deals.Application.DealsTestHarness;
using static UnitTests.Deals.Application.Editing.DealInputs;

namespace UnitTests.Deals.Application.Editing;

/// <summary>«Видалити» a deal and the warning about linked records (DEAL-003 R-07, R-08; SC-04).</summary>
public sealed class DeleteDealHandlerTests
{
    private static readonly Guid Client = Guid.Parse("0193a1b2-0000-7000-8000-0000000000bb");
    private DealsTestHarness _harness = null!;

    [SetUp]
    public void SetUp()
    {
        _harness = new DealsTestHarness();
        _harness.ActiveCustomers.Active[Client] = "ТОВ «Брев»";
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    private sealed class Counter(int payments) : IDealLinkCounter
    {
        public Task<IReadOnlyList<DealLinkCount>> CountAsync(Guid dealId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DealLinkCount>>(
                [new("payments", "Оплати", payments), new("production-orders", "Завдання в цех", 0)]);
    }

    [Test]
    public async Task A_deleted_deal_is_gone_from_the_list_the_card_and_the_client()
    {
        var id = (await _harness.CreateAsync(Input(Client))).Value.Id;

        var deleted = await _harness.DeleteAsync(id, 0);

        await using var db = _harness.NewContext();
        var card = await new GetDealHandler(db).Handle(new GetDealQuery(id), CancellationToken.None);
        var list = await new GetDealsHandler(db, new FakeDealCustomerLookup(), _harness.Staff).Handle(new GetDealsQuery(CustomerId: Client), CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(deleted.IsSuccess, Is.True);
            Assert.That(card.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(list.Value.Total, Is.Zero);
        });
    }

    [Test]
    public async Task A_stale_version_is_a_conflict_and_a_repeat_is_not_found()
    {
        var id = (await _harness.CreateAsync(Input(Client))).Value.Id;

        var stale = await _harness.DeleteAsync(id, 7);
        await _harness.DeleteAsync(id, 0);
        var repeat = await _harness.DeleteAsync(id, 0);

        Assert.Multiple(() =>
        {
            Assert.That(stale.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(repeat.Status, Is.EqualTo(ResultStatus.NotFound));
        });
    }

    [Test]
    public async Task The_import_does_not_bring_a_deleted_deal_back()
    {
        _harness.KeepinCrmReturns(Agreement(1));
        await _harness.ImportAsync();
        Guid id;
        await using (var read = _harness.NewContext()) id = (await read.Deals.AsNoTracking().SingleAsync()).Id.Value;
        await _harness.DeleteAsync(id, 0);

        var again = await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That((again.Value.Added, again.Value.DeletedInBrevi), Is.EqualTo((0, 1)));
            Assert.That(db.Deals.Count(), Is.Zero);
            Assert.That(db.Deals.IgnoreQueryFilters().Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Links_are_the_kinds_with_records_and_none_without_a_module()
    {
        var id = (await _harness.CreateAsync(Input(Client))).Value.Id;
        await using var db = _harness.NewContext();

        var none = await new GetDealLinksHandler(db, []).Handle(new GetDealLinksQuery(id), CancellationToken.None);
        var some = await new GetDealLinksHandler(db, [new Counter(2)]).Handle(new GetDealLinksQuery(id), CancellationToken.None);
        var missing = await new GetDealLinksHandler(db, []).Handle(new GetDealLinksQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(none.Value, Is.Empty);
            Assert.That(some.Value, Is.EqualTo(new[] { new DealLinkCount("payments", "Оплати", 2) }));
            Assert.That(missing.Status, Is.EqualTo(ResultStatus.NotFound));
        });
    }
}
