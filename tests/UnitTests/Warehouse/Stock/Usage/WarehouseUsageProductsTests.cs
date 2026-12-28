using Ardalis.Result;
using UnitTests.Production.Orders;
using Warehouse.Application.Features.Stock.Commands.CreateFabricIssue;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Shared.Plans;
using static UnitTests.Warehouse.Stock.WarehouseStockHandlerTests;

namespace UnitTests.Warehouse.Stock.Usage;

/// <summary>
/// «Кількість виробів цього списання» (WH-D78). The plan of the item of three products: 6,6 m «темно-сірий» and 0,9 m
/// «червоний», so one product takes 2,2 m and 0,3 m.
/// </summary>
public sealed class WarehouseUsageProductsTests
{
    private static readonly WarehouseActor Chief = new(4, false, false, true);
    private static readonly global::Production.Application.Features.Orders.Shared.Access.ProductionActor OrderManager =
        new(2, false, true, false);

    [Test]
    public async Task Each_colour_is_compared_with_the_plan_of_the_products_of_this_usage()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var card = await Use(workshop, orderId, itemId, version, 2, L(null, "Темно-сірий", 4.9m), L(null, "Червоний", 0.1m));

        var issue = card.Value.Issues.Single();
        Assert.Multiple(() =>
        {
            Assert.That((issue.UsedProducts, issue.IssuedQuantity), Is.EqualTo(((int?)2, (int?)null)));
            Assert.That(issue.Comparison.Select(x => (x.Color, x.Plan, x.Actual, x.Difference)), Is.EqualTo(new[]
                { ("Темно-сірий", 4.4m, 4.9m, 0.5m), ("Червоний", 0.6m, 0.1m, -0.5m) }), "colours never hide each other");
            Assert.That(card.Value.Plan.Select(x => (x.Planned, x.Overuse)), Is.EqualTo(new[] { (6.6m, 0m), (0.9m, 0m) }),
                "the plan of the whole item and its comparison stay");
        });
    }

    [Test]
    public async Task The_count_changes_neither_the_booking_nor_the_rest_of_the_plan_nor_the_stock()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var card = await Use(workshop, orderId, itemId, version, 1, L(null, "Темно-сірий", 5m));

        Assert.Multiple(() =>
        {
            Assert.That(card.Value.Plan.Select(x => (x.Missing, x.Reserved)), Is.EqualTo(new[] { (1.6m, 0m), (0.9m, 0m) }));
            Assert.That(card.Value.Cut, Is.EqualTo(0));
            Assert.That(card.Value.Issues.Single().Comparison.Select(x => x.Color), Is.EqualTo(new[] { "Темно-сірий" }),
                "a colour not written off yet is not an economy");
        });
        Assert.That(Pair(await List(workshop, Chief), "Темно-сірий").Meters, Is.EqualTo(15m));
    }

    [Test]
    public async Task A_replacement_is_not_compared_with_the_plan_of_another_fabric()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var card = await Use(workshop, orderId, itemId, version, 1, L("темно-сірий", "Сірий", 5m));

        Assert.That(card.Value.Issues.Single().Comparison, Is.Empty);
    }

    [Test]
    public async Task A_record_without_the_count_has_no_comparison_of_its_own()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var card = await Use(workshop, orderId, itemId, version, null, L(null, "Темно-сірий", 5m));

        Assert.That(card.Value.Issues.Single(), Has.Property("UsedProducts").Null.And.Property("Comparison").Empty);
    }

    [Test]
    public async Task More_products_than_the_item_has_are_refused_and_nothing_is_spent()
    {
        using var workshop = await Stocked();
        var (orderId, itemId, version) = await Order(workshop);

        var refused = await Use(workshop, orderId, itemId, version, 4, L(null, "Темно-сірий", 5m));

        Assert.That(refused.ValidationErrors.Single().ErrorMessage, Does.StartWith("Кількість виробів цього списання"));
        Assert.That(Pair(await List(workshop, Chief), "Темно-сірий").Meters, Is.EqualTo(20m));
    }

    [TestCase(0, null, false)]
    [TestCase(1, null, true)]
    [TestCase(1, 1, false)]
    public void The_count_is_positive_and_only_of_actual_usage(int used, int? cut, bool valid)
    {
        var command = new CreateFabricIssueCommand(Chief, 1, 1,
            new(Guid.NewGuid(), 1, 0, Day, cut, null, [L(null, "Сірий", 1m)], used));

        Assert.That(new CreateFabricIssueValidator().Validate(command).IsValid, Is.EqualTo(valid));
    }

    private static readonly DateOnly Day = new(2026, 11, 3);

    private static async Task<WarehouseTestHarness> Stocked()
    {
        var workshop = Workshop();
        foreach (var color in new[] { "Темно-сірий", "Червоний", "Сірий" })
            await Receive(workshop, Chief, "Opening", 20m, color);
        return workshop;
    }

    private static async Task<(int OrderId, int ItemId, int Version)> Order(WarehouseTestHarness workshop)
    {
        var order = (await ProductionOrderHandlerTests.Create(workshop.Workshop, OrderManager,
            ProductionOrderHandlerTests.Input())).Value;
        return (order.Id, order.Items[0].Id, order.Version);
    }

    private static async Task<Result<ProductionItemFabricResponse>> Use(WarehouseTestHarness workshop, int orderId,
        int itemId, int version, int? products, params FabricIssueLineInput[] lines)
    {
        workshop.Db.ChangeTracker.Clear();
        return await new CreateFabricIssueHandler(workshop.Production, workshop.Db, workshop.StockChanges(),
                workshop.Pairs(), workshop.Operations(), workshop.Plans(), workshop.Reservations(), workshop.ItemFabric(),
                workshop.History())
            .Handle(new(Chief, orderId, itemId, new(Guid.NewGuid(), version, 0, Day, null, null, lines, products)),
                CancellationToken.None);
    }
}
