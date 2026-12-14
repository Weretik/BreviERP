using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.Orders;
using Microsoft.EntityFrameworkCore;
using Production.Application.Features.Orders.Commands.UpdateProductionOrder;
using Warehouse.Application.Features.Stock.Commands.ReturnItemFabric;
using Warehouse.Application.Features.Stock.Queries.GetProductionItemFabric;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Shared.Plans;
using UnitTests.Production.Orders;
using static UnitTests.Warehouse.Stock.WarehouseStockHandlerTests;

namespace UnitTests.Warehouse;

/// <summary>
/// The fabric of an item by pair: issued, returned, used and over the plan of the products cut; the saved plan follows
/// the item (PRD-012, PRD-D74, PRD-D75).
/// </summary>
public sealed class WarehouseItemReturnTests
{
    private static readonly WarehouseActor Chief = new(4, false, false, true);
    private static readonly WarehouseActor Manager = new(2, false, true, false);
    private static readonly global::Production.Application.Features.Orders.Shared.Access.ProductionActor OrderChief =
        new(4, false, false, true);
    private static readonly global::Production.Application.Features.Orders.Shared.Access.ProductionActor OrderManager =
        new(2, false, true, false);
    private static readonly DateOnly Returned = new(2026, 11, 4);

    [Test]
    public async Task Unused_fabric_returns_to_the_stock_and_the_item_shows_what_it_used()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 10m);
        var (orderId, itemId, version) = await Order(workshop);
        var issued = await Issue(workshop, Chief, orderId, itemId, version, L("темно-сірий", "Темно-сірий", 7m));
        var operationId = Guid.NewGuid();

        var back = await Return(workshop, Chief, orderId, itemId, "Темно-сірий", 1m, operationId);
        var repeat = await Return(workshop, Chief, orderId, itemId, "Темно-сірий", 1m, operationId);
        var tooMuch = await Return(workshop, Chief, orderId, itemId, "Темно-сірий", 6.5m);
        var neverIssued = await Return(workshop, Chief, orderId, itemId, "Червоний", 1m);
        var byManager = await Return(workshop, Manager, orderId, itemId, "Темно-сірий", 1m);
        var stock = await List(workshop, Chief);
        var facts = await workshop.Facts().IssuesAsync(Returned, Returned.AddDays(1), CancellationToken.None);

        var before = issued.Value.Plan.Single(x => x.ColorKey == "темно-сірий");
        var after = back.Value.Plan.Single(x => x.ColorKey == "темно-сірий");
        Assert.Multiple(() =>
        {
            Assert.That((before.Issued, before.Consumed, before.CutPlan, before.Overuse), Is.EqualTo((7m, 7m, 6.6m, 0.4m)));
            Assert.That(back.IsSuccess, Is.True, string.Join("; ", back.ValidationErrors.Select(x => x.ErrorMessage)));
            Assert.That((after.Issued, after.Returned, after.Consumed, after.Overuse), Is.EqualTo((7m, 1m, 6m, 0m)));
            Assert.That(back.Value.Returned, Is.EqualTo(1m));
            Assert.That(back.Value.Pairs.Single().Consumed, Is.EqualTo(6m));
            Assert.That(repeat.IsSuccess, Is.True, "a repeat after a lost answer");
            Assert.That(Pair(stock, "Темно-сірий").Meters, Is.EqualTo(4m), "10 − 7 + 1, once");
            Assert.That(tooMuch.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(tooMuch.ValidationErrors.Single().ErrorMessage, Does.Contain("6 м"));
            Assert.That(neverIssued.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(byManager.Status, Is.EqualTo(ResultStatus.Forbidden));
            Assert.That(facts.Where(x => x.OrderId == orderId).Sum(x => x.Meters), Is.EqualTo(6m),
                "«Звіти цеху» count the issue less the return");
        });
    }

    [Test]
    public async Task Overuse_is_the_fact_above_the_whole_plan_even_when_cut_in_parts()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 20m);
        var (orderId, itemId, version) = await Order(workshop);
        await IssueCut(workshop, Chief, orderId, itemId, version, 1, [L("темно-сірий", "Темно-сірий", 4m)]);
        var partly = (await Card(workshop, orderId, itemId)).Plan.Single(x => x.ColorKey == "темно-сірий");
        var current = (await Card(workshop, orderId, itemId)).OrderVersion;
        await IssueCut(workshop, Chief, orderId, itemId, current, 2, [L("темно-сірий", "Темно-сірий", 3m)]);
        var whole = (await Card(workshop, orderId, itemId)).Plan.Single(x => x.ColorKey == "темно-сірий");

        Assert.Multiple(() =>
        {
            Assert.That((partly.Planned, partly.CutPlan, partly.Overuse), Is.EqualTo((6.6m, 2.2m, 0m)),
                "1 of 3 cut with 4 m: the fact stands against the whole plan of 6,6 m");
            Assert.That(whole.Overuse, Is.EqualTo(0.4m), "7 m used against 6,6 m planned for every product");
        });
    }

    [Test]
    public async Task The_saved_plan_follows_a_new_quantity_and_new_colours()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 20m);
        var (orderId, itemId, version) = await Order(workshop);
        await IssueCut(workshop, Chief, orderId, itemId, version, 1, [L("темно-сірий", "Темно-сірий", 2m)]);

        await Update(workshop, orderId, ProductionOrderHandlerTests.Details(6));
        var bigger = await Card(workshop, orderId, itemId);
        await Update(workshop, orderId, ProductionOrderHandlerTests.Details(6) with { MainColor = "Сірий" });
        var recoloured = await Card(workshop, orderId, itemId);

        var part = bigger.Plan.Single(x => x.ColorKey == "темно-сірий");
        Assert.Multiple(() =>
        {
            Assert.That(bigger.Quantity, Is.EqualTo(6));
            Assert.That(part.Planned, Is.EqualTo(13.2m), "the same 2,2 m per product for 6");
            Assert.That(part.Reserved, Is.EqualTo(11m), "13,2 − 2,2 already covered");
            Assert.That(bigger.PlanVersion, Is.EqualTo(1), "a new quantity keeps the plan version");
            Assert.That(recoloured.Plan.Select(x => x.ColorKey), Does.Contain("сірий"));
            Assert.That(recoloured.Plan.Select(x => x.ColorKey), Does.Not.Contain("темно-сірий"));
            Assert.That(recoloured.Issued, Is.EqualTo(2m), "what was issued stays");
        });
    }

    private static async Task<(int OrderId, int ItemId, int Version)> Order(WarehouseTestHarness workshop)
    {
        var order = (await ProductionOrderHandlerTests.Create(workshop.Workshop, OrderManager,
            ProductionOrderHandlerTests.Input())).Value;
        return (order.Id, order.Items[0].Id, order.Version);
    }

    private static async Task Update(WarehouseTestHarness workshop, int orderId,
        global::Production.Application.Features.Orders.Shared.Validation.ProductionItemDetailsInput details)
    {
        var production = workshop.Workshop;
        production.Db.ChangeTracker.Clear();
        var order = await production.Db.Orders.AsNoTracking().Include(x => x.Items)
            .SingleAsync(x => x.Id == new ProductionOrderId(orderId));
        var updated = await new UpdateProductionOrderHandler(production.Db, production.Staff, production.Cards(),
                production.EmbroideryLinks(), production.Colors(), production.Time)
            .Handle(new(OrderChief, orderId, new UpdateProductionOrderInput(order.Version, order.ClientName, order.OrderDate,
                null, [new(order.Items[0].Id.Value, details, null)])), CancellationToken.None);
        Assert.That(updated.IsSuccess, Is.True, string.Join("; ", updated.Errors.Concat(
            updated.ValidationErrors.Select(x => x.ErrorMessage))));
    }

    private static async Task<ProductionItemFabricResponse> Card(WarehouseTestHarness workshop, int orderId, int itemId)
    {
        workshop.Db.ChangeTracker.Clear();
        return (await new GetProductionItemFabricHandler(workshop.Production, workshop.ItemFabric())
            .Handle(new(Chief, orderId, itemId), CancellationToken.None)).Value;
    }

    private static async Task<Result<ProductionItemFabricResponse>> Return(WarehouseTestHarness workshop,
        WarehouseActor actor, int orderId, int itemId, string color, decimal meters, Guid? operationId = null)
    {
        workshop.Db.ChangeTracker.Clear();
        return await new ReturnItemFabricHandler(workshop.Production, workshop.Db, workshop.StockChanges(),
                workshop.Pairs(), workshop.Operations(), workshop.ItemFabric(), workshop.History())
            .Handle(new(actor, orderId, itemId, new(operationId ?? Guid.NewGuid(), "FAB-023", color, meters, Returned,
                "Залишок після розкрою")), CancellationToken.None);
    }
}
