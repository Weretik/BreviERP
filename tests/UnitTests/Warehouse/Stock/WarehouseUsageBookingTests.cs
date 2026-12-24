using Ardalis.Result;
using Production.Application.Features.Orders.Commands.SetProductionItemStages;
using UnitTests.Production.Orders;
using Warehouse.Application.Features.Stock.Commands.CreateFabricIssue;
using Warehouse.Application.Features.Stock.Commands.ReturnItemFabric;
using Warehouse.Application.Features.Stock.Queries.GetProductionItemFabric;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Shared.Plans;
using static UnitTests.Warehouse.Stock.WarehouseStockHandlerTests;

namespace UnitTests.Warehouse.Stock;

/// <summary>
/// The booking of an item goes when its fabric is written off, whatever fabric was taken, or when the item is
/// «Завершено» (WH-D71, WH-D72). The plan of the item: 6,6 m «темно-сірий» and 0,9 m «червоний».
/// </summary>
public sealed class WarehouseUsageBookingTests
{
    private static readonly WarehouseActor Chief = new(4, false, false, true);
    private static readonly global::Production.Application.Features.Orders.Shared.Access.ProductionActor OrderChief =
        new(4, false, false, true);
    private static readonly global::Production.Application.Features.Orders.Shared.Access.ProductionActor OrderManager =
        new(2, false, true, false);

    [Test]
    public async Task A_row_without_a_part_closes_the_part_of_its_fabric_whole()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var used = await Use(workshop, orderId, itemId, version, L(null, "Темно-сірий", 5m));

        Assert.Multiple(() =>
        {
            Assert.That(Purposes(used), Is.EqualTo(new[] { "Planned" }));
            Assert.That(Reserved(used), Is.EqualTo(new[] { 0m, 0.9m }), "5 of 6,6 m free the whole booking of that part only");
        });
    }

    [Test]
    public async Task Another_fabric_closes_the_only_open_part_and_no_part_when_several_are_open()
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
            Assert.That(Reserved(unclear), Is.EqualTo(new[] { 6.6m, 0.9m }));
            Assert.That(Purposes(replaced), Is.EqualTo(new[] { "Replacement", "Replacement" }));
            Assert.That(Reserved(replaced), Is.EqualTo(new[] { 0m, 0m }));
            Assert.That(beyond.IsSuccess, Is.True);
            Assert.That(beyond.Value.Plan.Select(x => x.Issued), Is.EqualTo(new[] { 5m, 2m }),
                "fabric beyond the closed plan is not the fact of a part");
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
            Assert.That(Reserved(lining), Is.EqualTo(new[] { 0m, 0.9m }));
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
    public async Task A_returned_replacement_comes_off_the_part_it_replaced()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);
        await Use(workshop, orderId, itemId, version, L("темно-сірий", "Сірий", 7m));

        var back = await Return(workshop, orderId, itemId, "Сірий", 1m, Guid.NewGuid());

        var dark = back.Value.Plan.Single(x => x.ColorKey == "темно-сірий");
        Assert.That((dark.Issued, dark.Returned, dark.Consumed, dark.Overuse), Is.EqualTo((7m, 1m, 6m, 0m)));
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
