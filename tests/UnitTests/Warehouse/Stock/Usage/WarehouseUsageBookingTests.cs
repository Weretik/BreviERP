using Ardalis.Result;
using Production.Application.Features.Orders.Commands.SetProductionItemStages;
using UnitTests.Production.Orders;
using Warehouse.Application.Features.Stock.Commands.CreateFabricIssue;
using Warehouse.Application.Features.Stock.Commands.ReturnItemFabric;
using Warehouse.Application.Features.Stock.Queries.GetProductionItemFabric;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Shared.Plans;
using static UnitTests.Warehouse.Stock.WarehouseStockHandlerTests;

namespace UnitTests.Warehouse.Stock.Usage;

/// <summary>
/// The booking of an item goes when its fabric is written off, whatever fabric was taken, or when the item is
/// «Завершено» (WH-D71, WH-D72); a replacement is a row of its own (WH-D74). The plan of the item: 6,6 m «темно-сірий» and 0,9 m «червоний».
/// </summary>
public sealed class WarehouseUsageBookingTests
{
    private static readonly WarehouseActor Chief = new(4, false, false, true);
    private static readonly global::Production.Application.Features.Orders.Shared.Access.ProductionActor OrderChief =
        new(4, false, false, true);
    private static readonly global::Production.Application.Features.Orders.Shared.Access.ProductionActor OrderManager =
        new(2, false, true, false);

    [Test]
    public async Task A_row_of_fewer_metres_than_planned_frees_the_whole_booking_of_the_item()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var used = await Use(workshop, orderId, itemId, version, L(null, "Темно-сірий", 5m));
        var pair = Pair(await List(workshop, Chief), "Темно-сірий");

        Assert.Multiple(() =>
        {
            Assert.That((pair.Meters, pair.Booked, pair.Free), Is.EqualTo((15m, 0m, 15m)), "only the 5 m entered leave the stock");
            Assert.That(Purposes(used), Is.EqualTo(new[] { "Planned" }));
            Assert.That(Reserved(used), Is.EqualTo(new[] { 0m, 0m }), "5 of 6,6 m free every planned fabric of the item");
            Assert.That(used.Value.Plan.Select(x => x.Missing), Is.EqualTo(new[] { 1.6m, 0.9m }),
                "«Перенести план у витрату» still offers what was not written off");
        });
    }

    [Test]
    public async Task Another_fabric_is_a_replacement_with_a_row_of_its_own_and_nothing_stays_booked()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var unclear = await Use(workshop, orderId, itemId, version, L(null, "Жовтий", 1m));
        await Use(workshop, orderId, itemId, version, L(null, "Темно-сірий", 5m));
        var replaced = await Use(workshop, orderId, itemId, version, L(null, "Жовтий", 1m), L(null, "Сірий", 1m));
        var beyond = await Use(workshop, orderId, itemId, version, L(null, "Жовтий", 1m));

        Assert.Multiple(() =>
        {
            Assert.That(unclear.IsSuccess, Is.True, "nobody is asked what was replaced");
            Assert.That(Purposes(unclear), Is.EqualTo(new[] { "Replacement" }));
            Assert.That(Reserved(unclear), Is.EqualTo(new[] { 0m, 0m }));
            Assert.That(Purposes(replaced), Is.EqualTo(new[] { "Replacement", "Replacement" }));
            Assert.That(Reserved(replaced), Is.EqualTo(new[] { 0m, 0m }));
            Assert.That(beyond.IsSuccess, Is.True);
            Assert.That(Purposes(beyond), Is.EqualTo(new[] { "Replacement" }));
            Assert.That(beyond.Value.Plan.Select(x => x.Issued), Is.EqualTo(new[] { 5m, 0m }),
                "a replacement is never the fact of the planned fabric");
            Assert.That(beyond.Value.Outside.Select(x => (x.Color, x.Issued)),
                Is.EquivalentTo(new[] { ("Жовтий", 3m), ("Сірий", 1m) }));
        });
    }

    [Test]
    public async Task Fabric_of_another_role_never_closes_the_main_fabric()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);
        await Use(workshop, orderId, itemId, version, L(null, "Темно-сірий", 5m, layer: "Upper"));

        var lining = await Use(workshop, orderId, itemId, version, L(null, "Жовтий", 4m, layer: "Lining"));

        Assert.Multiple(() =>
        {
            Assert.That(Purposes(lining), Is.EqualTo(new[] { "Additional" }), "«червоний» is the only open part, but it is the main fabric");
            Assert.That(Reserved(lining), Is.EqualTo(new[] { 0m, 0m }));
            var row = lining.Value.Outside.Single();
            Assert.That((row.Layer, row.Replaces, row.Overuse), Is.EqualTo(("Lining", false, 0m)));
        });
    }

    [Test]
    public async Task A_return_of_the_unused_metre_leaves_the_stock_right_and_a_repeat_changes_nothing()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 100m);
        var (orderId, itemId, version) = await Order(workshop);
        await Use(workshop, orderId, itemId, version, L(null, "Темно-сірий", 30m));
        var operation = Guid.NewGuid();

        await Return(workshop, orderId, itemId, "Темно-сірий", 1m, operation);
        var repeated = await Return(workshop, orderId, itemId, "Темно-сірий", 1m, operation);

        Assert.That(repeated.Value.Pairs.Single().Consumed, Is.EqualTo(29m));
        Assert.That(Pair(await List(workshop, Chief), "Темно-сірий").Meters, Is.EqualTo(71m));
    }

    [Test]
    public async Task A_completed_item_holds_no_fabric_until_it_goes_back_to_work()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        await Stage(workshop, orderId, itemId, version, "Complete");
        var completed = await Card(workshop, orderId, itemId);
        var free = Pair(await List(workshop, Chief), "Темно-сірий");
        await Stage(workshop, orderId, itemId, completed.OrderVersion, "Sewing");
        var back = await Card(workshop, orderId, itemId);
        var held = Pair(await List(workshop, Chief), "Темно-сірий");

        Assert.Multiple(() =>
        {
            Assert.That(completed.IsOpen, Is.True, "the order is not closed: usage may still be recorded");
            Assert.That(completed.Plan.Select(x => x.Reserved), Is.EqualTo(new[] { 0m, 0m }));
            Assert.That((free.Booked, free.Free), Is.EqualTo((0m, 20m)));
            Assert.That(back.Plan.Select(x => x.Reserved), Is.EqualTo(new[] { 6.6m, 0.9m }));
            Assert.That((held.Booked, held.Free), Is.EqualTo((6.6m, 13.4m)));
        });
    }

    [Test]
    public async Task An_old_line_without_a_part_counts_as_the_fact_of_its_fabric_colour_and_layer()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        // An issue by cutting keeps such lines without a part, as the records moved from the old «Цех» are.
        var old = await Issue(workshop, Chief, orderId, itemId, version, L(null, "Темно-сірий", 7m, layer: "Upper"),
            L(null, "Темно-сірий", 3m, layer: "Lining"), L(null, "Жовтий", 2m, layer: "Insulation"));
        var booked = Pair(await List(workshop, Chief), "Темно-сірий").Booked;

        var dark = old.Value.Plan.Single(x => x.ColorKey == "темно-сірий");
        Assert.Multiple(() =>
        {
            Assert.That((dark.Issued, dark.Consumed, dark.Reserved), Is.EqualTo((7m, 7m, 0m)));
            Assert.That(dark.Overuse, Is.EqualTo(0.4m), "7 of 6,6 m of the main fabric; the other layers are not counted");
            Assert.That(booked, Is.EqualTo(0m));
            Assert.That(Purposes(old), Is.EqualTo(new[] { "Planned", "Additional", "Additional" }));
            Assert.That(old.Value.Issued, Is.EqualTo(12m));
        });
    }

    [Test]
    public async Task A_replacement_and_its_return_never_mix_with_the_planned_fabric()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);
        await Use(workshop, orderId, itemId, version, L(null, "Темно-сірий", 6.7m, layer: "Upper"));
        await Use(workshop, orderId, itemId, version, L("темно-сірий", "Сірий", 2m));

        var back = await Return(workshop, orderId, itemId, "Сірий", 1m, Guid.NewGuid());

        var dark = back.Value.Plan.Single(x => x.ColorKey == "темно-сірий");
        var instead = back.Value.Outside.Single();
        Assert.Multiple(() =>
        {
            Assert.That((dark.Issued, dark.Returned, dark.Consumed, dark.Overuse), Is.EqualTo((6.7m, 0m, 6.7m, 0.1m)));
            Assert.That((instead.FabricCode, instead.Color, instead.Layer, instead.Replaces, instead.PlanColorKey),
                Is.EqualTo(("FAB-023", "Сірий", "Upper", true, "темно-сірий")));
            Assert.That((instead.Issued, instead.Returned, instead.Consumed, instead.Overuse), Is.EqualTo((2m, 1m, 1m, 1m)));
        });
    }

    [Test]
    public async Task A_replacement_within_the_plan_it_replaced_is_not_overuse()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);
        await Use(workshop, orderId, itemId, version, L(null, "Темно-сірий", 4m));

        var card = await Use(workshop, orderId, itemId, version, L("темно-сірий", "Сірий", 3m), L("червоний", "Жовтий", 0.5m));

        Assert.That(card.Value.Outside.Select(x => (x.Color, x.Overuse)),
            Is.EqualTo(new[] { ("Сірий", 0.4m), ("Жовтий", 0m) }), "what «червоний» saved does not hide 0,4 m of «темно-сірий»");
    }

    [Test]
    public async Task Usage_of_one_item_leaves_the_booking_of_another()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);
        await Order(workshop);

        await Use(workshop, orderId, itemId, version, L(null, "Жовтий", 1m));
        await Use(workshop, orderId, itemId, version, L(null, "Сірий", 1m));

        var pair = Pair(await List(workshop, Chief), "Темно-сірий");
        Assert.That((pair.Meters, pair.Booked, pair.Free), Is.EqualTo((20m, 6.6m, 13.4m)));
    }

    private static readonly DateOnly Day = new(2026, 11, 3);

    private static async Task<WarehouseTestHarness> Stocked()
    {
        var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 20m);
        await Receive(workshop, Chief, "Opening", 10m, "Сірий");
        await Receive(workshop, Chief, "Opening", 5m, "Жовтий");
        return workshop;
    }

    private static async Task<(int OrderId, int ItemId, int Version)> Order(WarehouseTestHarness workshop)
    {
        var order = (await ProductionOrderHandlerTests.Create(workshop.Workshop, OrderManager,
            ProductionOrderHandlerTests.Input())).Value;
        return (order.Id, order.Items[0].Id, order.Version);
    }

    /// <summary>«Фактична витрата»: no cut count.</summary>
    private static Task<Result<ProductionItemFabricResponse>> Use(WarehouseTestHarness workshop, int orderId, int itemId,
        int version, params FabricIssueLineInput[] lines)
    {
        workshop.Db.ChangeTracker.Clear();
        return IssueCut(workshop, Chief, orderId, itemId, version, null, lines);
    }

    private static async Task<Result<ProductionItemFabricResponse>> Return(WarehouseTestHarness workshop, int orderId,
        int itemId, string color, decimal meters, Guid operationId) =>
        await new ReturnItemFabricHandler(workshop.Production, workshop.Db, workshop.StockChanges(), workshop.Pairs(),
                workshop.Operations(), workshop.ItemFabric(), workshop.History())
            .Handle(new(Chief, orderId, itemId, new(operationId, "FAB-023", color, meters, Day, null)),
                CancellationToken.None);

    private static async Task Stage(WarehouseTestHarness workshop, int orderId, int itemId, int version, string stage)
    {
        workshop.Workshop.Db.ChangeTracker.Clear();
        var changed = await new SetProductionItemStagesHandler(workshop.Workshop.Tracking())
            .Handle(new(OrderChief, orderId, itemId, new(version, [stage])), CancellationToken.None);
        Assert.That(changed.IsSuccess, Is.True, string.Join("; ", changed.Errors));
    }

    private static async Task<ProductionItemFabricResponse> Card(WarehouseTestHarness workshop, int orderId, int itemId) =>
        (await new GetProductionItemFabricHandler(workshop.Production, workshop.ItemFabric())
            .Handle(new(Chief, orderId, itemId), CancellationToken.None)).Value;

    private static IEnumerable<string> Purposes(Result<ProductionItemFabricResponse> card) =>
        card.Value.Issues[0].Lines.Select(x => x.Purpose);

    private static IEnumerable<decimal> Reserved(Result<ProductionItemFabricResponse> card) =>
        card.Value.Plan.Select(x => x.Reserved);
}
