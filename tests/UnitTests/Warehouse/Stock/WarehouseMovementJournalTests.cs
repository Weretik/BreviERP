using Ardalis.Result;
using Warehouse.Domain.Stock.Movements;
using static UnitTests.Warehouse.Stock.WarehouseStockHandlerTests;
using Warehouse.Application.Features.Stock.Commands.IssueFabric;
using Warehouse.Application.Features.Stock.Queries.GetFabricMovements;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Queries.GetFabricMovements.Results;

namespace UnitTests.Warehouse.Stock;

/// <summary>«Рух тканини» search, period, kind chips and pair balance (WH-007).</summary>
public sealed class WarehouseMovementJournalTests
{
    private static readonly WarehouseActor Chief = new(4, false, false, true);

    [Test]
    public async Task The_pair_balance_follows_every_code_of_the_fabric_in_ledger_order()
    {
        using var workshop = Workshop();
        await Seed(workshop);
        var rows = (await Page(workshop, new(Chief, 1, FabricMovementFilter.All, null, null, null))).Rows;

        Assert.Multiple(() =>
        {
            Assert.That(rows.Select(x => (x.Kind, x.PairMetersAfter)),
                Is.EqualTo(new (FabricMovementKind, decimal?)[]
                {
                    (FabricMovementKind.Issue, 12.5m), (FabricMovementKind.Receipt, 15.5m), (FabricMovementKind.Opening, 10m)
                }));
            Assert.That(rows[1].FabricCode, Is.EqualTo("FAB-067"), "the receipt is on the alias line");
        });
    }

    [Test]
    public async Task Counts_follow_the_search_and_period_but_not_the_kind()
    {
        using var workshop = Workshop();
        await Seed(workshop);
        var all = await Page(workshop, new(Chief, 1, FabricMovementFilter.OneOffIssue, null, null, null));
        var supplier = await Page(workshop,
            new(Chief, 1, FabricMovementFilter.All, null, null, null, "  ЧЕРКАСИ  ", null, null));
        var period = await Page(workshop, new(Chief, 1, FabricMovementFilter.All, null, null, null, null,
            new DateOnly(2026, 11, 5), new DateOnly(2026, 11, 5)));
        var words = await Page(workshop,
            new(Chief, 1, FabricMovementFilter.All, null, null, null, "зразки грета", null, null));

        Assert.Multiple(() =>
        {
            Assert.That(all.Rows.Single().Destination, Is.EqualTo("Зразки"));
            Assert.That(all.Total, Is.EqualTo(1));
            Assert.That(all.Counts, Is.EqualTo(new FabricMovementCountsResponse(3, 1, 0, 1, 0, 1, 0)));
            Assert.That(supplier.Rows.Single().Kind, Is.EqualTo(FabricMovementKind.Receipt));
            Assert.That(supplier.Counts!.All, Is.EqualTo(1));
            Assert.That(period.Rows.Single().Kind, Is.EqualTo(FabricMovementKind.Receipt));
            Assert.That(words.Rows.Single().Kind, Is.EqualTo(FabricMovementKind.Issue), "every word must be found");
        });
    }

    [Test]
    public async Task The_supplier_card_finds_receipts_by_the_supplier_or_its_typed_name()
    {
        using var workshop = Workshop();
        workshop.Reference.Suppliers.Add(new(9, "черкаси вв"));
        await Seed(workshop);
        var cherkasy = await Page(workshop, new(Chief, 1, FabricMovementFilter.All, null, null, null, SupplierId: 9));
        var other = await Page(workshop, new(Chief, 1, FabricMovementFilter.All, null, null, null, SupplierId: 7));

        Assert.Multiple(() =>
        {
            Assert.That(cherkasy.Rows.Select(x => x.Kind), Is.EqualTo(new[] { FabricMovementKind.Receipt }), "the name matches without case");
            Assert.That(other.Total, Is.Zero);
        });
    }

    [Test]
    public async Task The_search_finds_the_fabric_by_any_code_of_its_group_and_by_colour()
    {
        using var workshop = Workshop();
        await Seed(workshop);
        var canonical = await Page(workshop,
            new(Chief, 1, FabricMovementFilter.All, null, null, null, "fab-023", null, null));
        var colour = await Page(workshop,
            new(Chief, 1, FabricMovementFilter.All, null, null, null, "темно-сірий зразки", null, null));
        var nothing = await Page(workshop,
            new(Chief, 1, FabricMovementFilter.All, null, null, null, "ц-999", null, null));

        Assert.Multiple(() =>
        {
            Assert.That(canonical.Total, Is.EqualTo(3), "the alias line FAB-067 belongs to FAB-023");
            Assert.That(colour.Rows.Single().Destination, Is.EqualTo("Зразки"));
            Assert.That(nothing.Total, Is.Zero);
            Assert.That(nothing.Counts!.All, Is.Zero);
        });
    }

    [Test]
    public void A_period_must_not_end_before_it_starts()
    {
        var result = new GetFabricMovementsValidator().Validate(new GetFabricMovementsQuery(Chief, 1,
            FabricMovementFilter.All, null, null, null, null, new DateOnly(2026, 11, 6), new DateOnly(2026, 11, 5)));
        Assert.That(result.IsValid, Is.False);
    }

    private static async Task Seed(WarehouseTestHarness workshop)
    {
        await Receive(workshop, Chief, "Opening", 10m, date: new DateOnly(2026, 11, 4));
        await Receive(workshop, Chief, "Receipt", 5.5m, fabricId: 67, supplier: "Черкаси ВВ",
            date: new DateOnly(2026, 11, 5));
        var version = Pair(await List(workshop, Chief), "Темно-сірий").Version;
        var issued = await new IssueFabricHandler(workshop.StockChanges(), workshop.Pairs(), workshop.Operations())
            .Handle(new(Chief, new(Guid.NewGuid(), "FAB-023", "Темно-сірий", version, 3m, new DateOnly(2026, 11, 6),
                "Зразки", null)), CancellationToken.None);
        Assert.That(issued.Status, Is.EqualTo(ResultStatus.Ok));
    }

    private static async Task<FabricMovementPageResponse> Page(WarehouseTestHarness workshop,
        GetFabricMovementsQuery query) =>
        (await new GetFabricMovementsHandler(workshop.Db, workshop.Reference).Handle(query, CancellationToken.None)).Value;
}
