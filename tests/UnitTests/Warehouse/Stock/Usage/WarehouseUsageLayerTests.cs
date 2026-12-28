using Ardalis.Result;
using UnitTests.Production.Orders;
using Warehouse.Application.Features.Stock.Commands.CreateFabricIssue;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Shared.Plans;
using Warehouse.Domain.Stock.Plans;
using Warehouse.Domain.Stock.Plans.Facts;
using static UnitTests.Warehouse.Stock.WarehouseStockHandlerTests;

namespace UnitTests.Warehouse.Stock.Usage;

/// <summary>
/// Lining and insulation are never the fact of the main fabric (WH-D76), and the plan offers the metres not written off
/// yet (WH-D77). The plan of the item: 6,6 m «темно-сірий» and 0,9 m «червоний», main fabric only.
/// </summary>
public sealed class WarehouseUsageLayerTests
{
    private static readonly WarehouseActor Chief = new(4, false, false, true);
    private static readonly global::Production.Application.Features.Orders.Shared.Access.ProductionActor OrderManager =
        new(2, false, true, false);

    [TestCase(null, TestName = "Lining and insulation of an old record without a role")]
    [TestCase("Upper", TestName = "Lining and insulation left as the main fabric in the form")]
    public async Task Lining_and_insulation_are_not_in_the_plan_of_the_main_fabric(string? layer)
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);
        await Use(workshop, orderId, itemId, version, L(null, "Темно-сірий", 5m), L(null, "Червоний", 1.4m));

        var card = await Use(workshop, orderId, itemId, version, L(null, "Сірий", 7m, "FAB-040", layer: layer),
            L(null, "Сірий", 8m, "FAB-078", layer: layer));

        Assert.Multiple(() =>
        {
            Assert.That(card.Value.Plan.Select(x => (x.Consumed, x.Overuse)), Is.EqualTo(new[] { (5m, 0m), (1.4m, 0.5m) }),
                "the overuse of one colour stays, whatever another one saved");
            Assert.That(card.Value.Outside.Select(x => (x.FabricCode, x.Layer, x.Replaces, x.Consumed, x.Overuse)),
                Is.EquivalentTo(new[] { ("FAB-040", "Lining", false, 7m, 0m), ("FAB-078", "Insulation", false, 8m, 0m) }));
            Assert.That(card.Value.Issues[0].Lines.Select(x => x.Purpose), Is.All.EqualTo("Additional"));
        });
    }

    [Test]
    public async Task Lining_never_closes_the_only_part_of_the_main_fabric_nobody_touched()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);
        await Use(workshop, orderId, itemId, version, L(null, "Темно-сірий", 6.6m));

        var card = await Use(workshop, orderId, itemId, version, L(null, "Сірий", 7m, "FAB-040", layer: "Upper"));

        Assert.That(card.Value.Plan.Select(x => x.Missing), Is.EqualTo(new[] { 0m, 0.9m }));
    }

    [Test]
    public async Task The_plan_offers_only_the_metres_not_written_off_and_nothing_of_a_closed_part()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var part = await Use(workshop, orderId, itemId, version, L("темно-сірий", "Темно-сірий", 0.25m));
        var closed = await Use(workshop, orderId, itemId, version, L("темно-сірий", "Темно-сірий", 6.35m));

        Assert.Multiple(() =>
        {
            Assert.That(part.Value.Plan.Select(x => (x.Covered, x.Missing, x.Reserved)),
                Is.EqualTo(new[] { (0.25m, 6.35m, 0m), (0m, 0.9m, 0m) }), "the rest is offered, but not booked");
            Assert.That(closed.Value.Plan.Select(x => x.Missing), Is.EqualTo(new[] { 0m, 0.9m }));
            Assert.That(closed.Value.Issued, Is.EqualTo(6.6m), "only the metres entered are spent, once");
        });
    }

    [Test]
    public async Task A_replacement_closes_the_metres_of_the_part_it_names()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var card = await Use(workshop, orderId, itemId, version, L("темно-сірий", "Сірий", 2m));

        Assert.That(card.Value.Plan.Select(x => x.Missing), Is.EqualTo(new[] { 4.6m, 0.9m }));
        Assert.That(card.Value.Outside.Single().Replaces, Is.True);
    }

    [TestCase("Підкладка поліестерова", FabricLayer.Lining)]
    [TestCase("Тканина підкладкова 190T", FabricLayer.Lining)]
    [TestCase("Синтепон 100", FabricLayer.Insulation)]
    [TestCase("Утеплювач 150", FabricLayer.Insulation)]
    [TestCase("Софтшелл на флісовій підкладці", null)]
    [TestCase("Тканина «Асіда»", null)]
    public void The_name_tells_lining_and_insulation(string name, FabricLayer? expected) =>
        Assert.That(FabricRoles.Extra(name), Is.EqualTo(expected));

    [Test]
    public void The_plan_and_a_stated_extra_role_win_over_the_name()
    {
        FabricItemPlanPart[] plan = [FabricItemPlanPart.Create("FAB-040", "Сірий", "сірий", FabricLayer.Upper, 5m)];

        Assert.Multiple(() =>
        {
            Assert.That(FabricRoles.Of(plan, "FAB-040", "Підкладка", FabricLayer.Upper), Is.EqualTo(FabricLayer.Upper));
            Assert.That(FabricRoles.Of(plan, "FAB-041", "Підкладка", FabricLayer.Fleece), Is.EqualTo(FabricLayer.Fleece));
            Assert.That(FabricRoles.Of(plan, "FAB-005", "Оксфорд", null), Is.Null, "nothing tells the role: not a replacement");
        });
    }

    private static async Task<WarehouseTestHarness> Stocked()
    {
        var workshop = Workshop();
        workshop.Reference.Fabrics.Add(new(40, "FAB-040", "Підкладка поліестерова", 40m, "100% поліестер", "60", "Тексика"));
        workshop.Reference.Fabrics.Add(new(78, "FAB-078", "Синтепон 100", 30m, "100% пе", "100", "Тексика"));
        foreach (var color in new[] { "Темно-сірий", "Червоний", "Сірий" })
            await Receive(workshop, Chief, "Opening", 20m, color);
        await Receive(workshop, Chief, "Opening", 20m, "Сірий", fabricId: 40);
        await Receive(workshop, Chief, "Opening", 20m, "Сірий", fabricId: 78);
        return workshop;
    }

    private static async Task<(int OrderId, int ItemId, int Version)> Order(WarehouseTestHarness workshop)
    {
        var order = (await ProductionOrderHandlerTests.Create(workshop.Workshop, OrderManager,
            ProductionOrderHandlerTests.Input())).Value;
        return (order.Id, order.Items[0].Id, order.Version);
    }

    private static async Task<Result<ProductionItemFabricResponse>> Use(WarehouseTestHarness workshop, int orderId,
        int itemId, int version, params FabricIssueLineInput[] lines)
    {
        workshop.Db.ChangeTracker.Clear();
        var card = await IssueCut(workshop, Chief, orderId, itemId, version, null, lines);
        Assert.That(card.IsSuccess, Is.True, string.Join("; ", card.ValidationErrors.Select(x => x.ErrorMessage)));
        return card;
    }
}
