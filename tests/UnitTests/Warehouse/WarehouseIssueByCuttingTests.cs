using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.People;
using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using UnitTests.Production;
using static UnitTests.Warehouse.Stock.WarehouseStockHandlerTests;
using Warehouse.Application.Features.Stock.Commands.CreateFabricIssue;
using Warehouse.Application.Features.Stock.Commands.EditFabricMovement;
using Warehouse.Application.Features.Stock.Commands.RefreshItemFabricPlan;
using Warehouse.Application.Features.Stock.Commands.VoidFabricMovement;
using Warehouse.Application.Features.Stock.Queries.GetFabricMovements;
using Warehouse.Application.Features.Stock.Queries.GetProductionItemFabric;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Queries.GetFabricMovements.Results;
using Warehouse.Application.Features.Stock.Shared.Operations;
using Warehouse.Application.Features.Stock.Shared.Plans;
using UnitTests.Production.Orders;

namespace UnitTests.Warehouse;

/// <summary>«Видача» by actual cutting: plan of the products cut, saved plan, edits of order issues (WH-004).</summary>
public sealed class WarehouseIssueByCuttingTests
{
    private static readonly WarehouseActor Chief = new(4, false, false, true);
    private static readonly global::Production.Application.Features.Orders.Shared.Access.ProductionActor OrderManager = new(2, false, true, false);

    [Test]
    public async Task Two_lines_of_one_part_are_compared_with_its_plan_once()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 10m);
        await Receive(workshop, Chief, "Opening", 5m, "Сірий");
        var (orderId, itemId, version) = await Order(workshop);

        // All three products: the plan of «темно-сірий» is 6,6 m; the cutter used 4 m of it and 2,5 m of another colour.
        var issued = await IssueCut(workshop, Chief, orderId, itemId, version, 3,
            [L("темно-сірий", "Темно-сірий", 4m), L("темно-сірий", "Сірий", 2.5m)]);

        Assert.That(issued.IsSuccess, Is.True, string.Join("; ", issued.ValidationErrors.Select(x => x.ErrorMessage)));
        var issue = issued.Value.Issues.Single();
        var dark = issue.Comparison.Single(x => x.PlanColorKey == "темно-сірий");
        Assert.Multiple(() =>
        {
            Assert.That(issue.Lines.Select(x => x.Purpose), Is.EqualTo(new[] { "Planned", "Replacement" }));
            Assert.That(issue.Lines.Select(x => x.CoveredMeters), Is.EqualTo(new[] { 4m, 2.6m }),
                "the plan goes to the lines in order, the rest to the last one");
            Assert.That((dark.Plan, dark.Actual, dark.Difference), Is.EqualTo((6.6m, 6.5m, -0.1m)));
            Assert.That(dark.PerProduct, Is.EqualTo(2.167m));
            var part = issued.Value.Plan.Single(x => x.ColorKey == "темно-сірий");
            Assert.That((part.Covered, part.Missing, part.Reserved), Is.EqualTo((6.6m, 0m, 0m)));
        });
    }

    [Test]
    public async Task The_plan_is_saved_at_the_first_issue_and_changes_only_by_refresh()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 20m);
        var (orderId, itemId, version) = await Order(workshop);
        var first = await IssueCut(workshop, Chief, orderId, itemId, version, 1, [L("темно-сірий", "Темно-сірий", 2m)]);
        await SetNorm(workshop, 3m);

        var card = await Card(workshop, orderId, itemId);
        var stale = await IssueCut(workshop, Chief, orderId, itemId, version, 1, [L("темно-сірий", "Темно-сірий", 2m)],
            planVersion: 0);
        var refreshed = await Refresh(workshop, orderId, itemId, version, 1);
        var again = await Refresh(workshop, orderId, itemId, version, 2);
        var history = await workshop.Workshop.Db.OrderChanges.Where(x => x.Field == "Тканина")
            .Select(x => x.After).ToListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(first.Value.Issues.Single().Comparison.Single().Plan, Is.EqualTo(2.2m), "6,6 × 1 / 3");
            Assert.That((card.PlanVersion, card.Plan.Single(x => x.ColorKey == "темно-сірий").Planned),
                Is.EqualTo((1, 6.6m)), "a norm change does not touch the saved plan");
            Assert.That(stale.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(refreshed.IsSuccess, Is.True, string.Join("; ", refreshed.Errors));
            Assert.That((refreshed.Value.PlanVersion, refreshed.Value.Plan.Single(x => x.ColorKey == "темно-сірий").Planned),
                Is.EqualTo((2, 9m)));
            Assert.That(refreshed.Value.Plan.Single(x => x.ColorKey == "темно-сірий").Missing, Is.EqualTo(6.8m));
            Assert.That(again.Status, Is.EqualTo(ResultStatus.Invalid), "the norm did not change since");
            Assert.That(history, Has.Some.StartsWith("План тканини оновлено"));
        });
    }

    [Test]
    public async Task A_repeat_moves_nothing_and_more_products_than_the_item_has_are_refused()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 10m);
        var (orderId, itemId, version) = await Order(workshop);
        var operationId = Guid.NewGuid();
        FabricIssueLineInput[] lines = [L("темно-сірий", "Темно-сірий", 3m)];

        var first = await IssueCut(workshop, Chief, orderId, itemId, version, 1, lines, operationId);
        var repeat = await IssueCut(workshop, Chief, orderId, itemId, version, 1, lines, operationId, planVersion: 0);
        var otherData = await IssueCut(workshop, Chief, orderId, itemId, version, 2, lines, operationId);
        var tooMany = await IssueCut(workshop, Chief, orderId, itemId, version, 4, lines);
        var stock = await List(workshop, Chief);

        Assert.Multiple(() =>
        {
            Assert.That(first.IsSuccess, Is.True);
            Assert.That(repeat.IsSuccess, Is.True, "the same form after a lost answer");
            Assert.That(repeat.Value.Issues, Has.Count.EqualTo(1));
            Assert.That(otherData.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(tooMany.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(Pair(stock, "Темно-сірий").Meters, Is.EqualTo(7m));
        });
    }

    [Test]
    public async Task Editing_or_voiding_an_order_issue_restates_its_line()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 10m);
        var (orderId, itemId, version) = await Order(workshop);
        await IssueCut(workshop, Chief, orderId, itemId, version, 3, [L("темно-сірий", "Темно-сірий", 6m)]);
        var row = await IssueRow(workshop, itemId);

        var edited = await Edit(workshop, row, 6.5m);
        var afterEdit = await Card(workshop, orderId, itemId);
        var voided = await new VoidFabricMovementHandler(workshop.StockChanges(), workshop.Pairs(),
                workshop.Operations(), Revisions(workshop))
            .Handle(new(Chief, row.Id, new(Guid.NewGuid(), 1, "Видали не на те завдання")), CancellationToken.None);
        var afterVoid = await Card(workshop, orderId, itemId);
        var stock = await List(workshop, Chief);

        Assert.Multiple(() =>
        {
            Assert.That(row.CanEdit, Is.True);
            Assert.That(row.CanReverse, Is.False, "an order issue is reversed as a whole package");
            Assert.That(edited.IsSuccess, Is.True, string.Join("; ", edited.Errors.Concat(edited.ValidationErrors.Select(x => x.ErrorMessage))));
            Assert.That(afterEdit.Issued, Is.EqualTo(6.5m));
            Assert.That(afterEdit.Issues.Single().Comparison.Single().Actual, Is.EqualTo(6.5m));
            Assert.That(voided.IsSuccess, Is.True);
            var line = afterVoid.Issues.Single().Lines.Single();
            Assert.That((line.IsVoided, line.CoveredMeters, line.Meters), Is.EqualTo((true, 0m, 0m)));
            Assert.That(afterVoid.Plan.Single(x => x.ColorKey == "темно-сірий").Reserved, Is.EqualTo(6.6m),
                "the reservation comes back");
            Assert.That(Pair(stock, "Темно-сірий").Meters, Is.EqualTo(10m));
        });
    }

    [Test]
    public async Task A_line_spent_over_two_offers_keeps_its_pair()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 2m);
        await Receive(workshop, Chief, "Receipt", 5m, fabricId: 67, supplier: "Черкаси ВВ");
        await Receive(workshop, Chief, "Opening", 1m, "Сірий");
        var (orderId, itemId, version) = await Order(workshop);
        var issued = await IssueCut(workshop, Chief, orderId, itemId, version, 3, [L("темно-сірий", "Темно-сірий", 4m)]);
        var row = await IssueRow(workshop, itemId);

        var moved = await Edit(workshop, row, row.Delta * -1, fabricCode: "FAB-023", color: "Сірий");
        var dated = await Edit(workshop, row, row.Delta * -1, date: row.OperationDate.AddDays(-1));

        Assert.Multiple(() =>
        {
            Assert.That(issued.Value.Issues.Single().Lines.Single().Meters, Is.EqualTo(4m), "one line, two movements");
            Assert.That(moved.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(dated.IsSuccess, Is.True, "the date and metres of each movement may still change");
        });
    }

    [Test]
    public async Task An_issue_larger_than_the_stock_is_refused_with_the_shortage_and_changes_nothing()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 10m);
        var (orderId, itemId, version) = await Order(workshop);
        var operationId = Guid.NewGuid();

        // 6 m and 6 m of the same pair: 12 m asked, 10 m on the shelf.
        var refused = await IssueCut(workshop, Chief, orderId, itemId, version, 3,
            [L("темно-сірий", "Темно-сірий", 6m), L(null, "Темно-сірий", 6m, layer: "Lining")], operationId);
        workshop.Db.ChangeTracker.Clear(); // a request is one scope: the refused attempt leaves nothing behind
        var exact = await IssueCut(workshop, Chief, orderId, itemId, version, 3,
            [L("темно-сірий", "Темно-сірий", 10m)]);
        var list = await List(workshop, Chief);

        Assert.Multiple(() =>
        {
            Assert.That(refused.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(refused.ValidationErrors.Single().ErrorMessage, Is.EqualTo("Не вистачає 2 м: на складі 10 м."));
            Assert.That(exact.IsSuccess, Is.True, "all the stock may be issued");
            Assert.That(Pair(list, "Темно-сірий").Meters, Is.EqualTo(0m));
        });
        workshop.Db.ChangeTracker.Clear();
        Assert.That(workshop.Db.StockOperations.Any(x => x.Id == new global::Warehouse.Domain.Stock.Movements.Identifiers.StockOperationId(operationId)), Is.False, "a refusal records no operation");
    }

    [Test]
    public async Task Actual_usage_spends_the_chosen_pairs_on_their_own_days_and_keeps_the_plan()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 20m, date: Day.AddDays(-10));
        await Receive(workshop, Chief, "Opening", 10m, "Сірий", date: Day.AddDays(-10));
        await Receive(workshop, Chief, "Opening", 5m, "Жовтий", date: Day.AddDays(-10));
        var (orderId, itemId, version) = await Order(workshop);
        var before = await Card(workshop, orderId, itemId);

        // «Фактична витрата» without a cut count: the planned pair, another grey instead of it, and a fabric of no
        // named part, which closes the only part still open.
        var used = await Use(workshop, orderId, itemId, version,
            L("темно-сірий", "Темно-сірий", 3m) with { UsedOn = Day.AddDays(-2) },
            L("темно-сірий", "Сірий", 2m) with { UsedOn = Day.AddDays(-1) },
            L(null, "Жовтий", 1.5m));
        var stock = await List(workshop, Chief);

        Assert.That(used.IsSuccess, Is.True, string.Join("; ", used.ValidationErrors.Select(x => x.ErrorMessage)));
        var issue = used.Value.Issues.Single();
        Assert.Multiple(() =>
        {
            Assert.That(issue.IssuedQuantity, Is.Null, "actual usage asks for no cut count");
            Assert.That(issue.Lines.Select(x => x.Purpose), Is.EqualTo(new[] { "Planned", "Replacement", "Replacement" }));
            Assert.That(issue.Lines.SelectMany(x => x.Movements).Select(x => x.OperationDate),
                Is.EqualTo(new[] { Day.AddDays(-2), Day.AddDays(-1), Day }), "each row keeps its own day");
            Assert.That(issue.Lines.SelectMany(x => x.Movements).Select(x => (x.Color, x.Meters)),
                Is.EqualTo(new[] { ("Темно-сірий", 3m), ("Сірий", 2m), ("Жовтий", 1.5m) }));
            Assert.That(issue.Lines.SelectMany(x => x.Movements).All(x => x.Id > 0 && !x.IsVoided), Is.True);
            Assert.That(used.Value.Plan.Select(x => (x.ColorKey, x.Planned)),
                Is.EqualTo(before.Plan.Select(x => (x.ColorKey, x.Planned))), "the plan stays as it was");
            Assert.That((Pair(stock, "Темно-сірий").Meters, Pair(stock, "Сірий").Meters, Pair(stock, "Жовтий").Meters),
                Is.EqualTo((17m, 8m, 3.5m)));
        });
    }

    [Test]
    public async Task Correcting_an_actual_usage_row_changes_the_same_movement_and_spends_nothing_twice()
    {
        using var workshop = Workshop();
        await Receive(workshop, Chief, "Opening", 20m, date: Day.AddDays(-10));
        var (orderId, itemId, version) = await Order(workshop);
        var operationId = Guid.NewGuid();
        var used = await Use(workshop, orderId, itemId, version, operationId, L("темно-сірий", "Темно-сірий", 4m));
        var repeat = await Use(workshop, orderId, itemId, version, operationId, L("темно-сірий", "Темно-сірий", 4m));
        var movement = used.Value.Issues.Single().Lines.Single().Movements.Single();
        var row = await IssueRow(workshop, itemId);

        var edited = await Edit(workshop, row, 5m, date: Day.AddDays(-3));
        var card = await Card(workshop, orderId, itemId);
        var stock = await List(workshop, Chief);

        Assert.Multiple(() =>
        {
            Assert.That(repeat.IsSuccess, Is.True, "a lost answer is replayed");
            Assert.That(row.Id, Is.EqualTo(movement.Id));
            Assert.That(edited.IsSuccess, Is.True, string.Join("; ", edited.ValidationErrors.Select(x => x.ErrorMessage)));
            var after = card.Issues.Single().Lines.Single().Movements.Single();
            Assert.That((after.Id, after.Meters, after.OperationDate, after.Revision),
                Is.EqualTo((movement.Id, 5m, Day.AddDays(-3), 1)));
            Assert.That(Pair(stock, "Темно-сірий").Meters, Is.EqualTo(15m), "20 − 5, not 20 − 4 − 5");
        });
    }

    [Test]
    public async Task A_cut_count_when_given_must_be_positive()
    {
        var validator = new CreateFabricIssueValidator();
        CreateFabricIssueCommand Command(int? cut, DateOnly? usedOn = null) => new(Chief, 1, 1,
            new(Guid.NewGuid(), 1, 0, Day, cut, null, [L("темно-сірий", "Темно-сірий", 1m) with { UsedOn = usedOn }]));

        var withoutCount = await validator.ValidateAsync(Command(null));
        var zero = await validator.ValidateAsync(Command(0));
        var ancient = await validator.ValidateAsync(Command(null, new DateOnly(1800, 1, 1)));

        Assert.Multiple(() =>
        {
            Assert.That(withoutCount.IsValid, Is.True, string.Join("; ", withoutCount.Errors));
            Assert.That(zero.IsValid, Is.False);
            Assert.That(ancient.Errors.Select(x => x.PropertyName), Has.Some.Contains("UsedOn"));
        });
    }

    [Test]
    public void The_plan_of_a_cut_is_rounded_half_up_to_hundredths()
    {
        Assert.Multiple(() =>
        {
            Assert.That(global::Warehouse.Domain.Stock.Plans.FabricItemPlan.ComparisonPlan(30m, 4, 10), Is.EqualTo(12m), "A16");
            Assert.That(global::Warehouse.Domain.Stock.Plans.FabricItemPlan.ComparisonPlan(6.6m, 1, 3), Is.EqualTo(2.2m));
            Assert.That(global::Warehouse.Domain.Stock.Plans.FabricItemPlan.ComparisonPlan(0.25m, 1, 2), Is.EqualTo(0.13m));
        });
    }

    private static Task<Result<ProductionItemFabricResponse>> Use(WarehouseTestHarness workshop, int orderId, int itemId,
        int version, params FabricIssueLineInput[] lines) => Use(workshop, orderId, itemId, version, Guid.NewGuid(), lines);

    /// <summary>«Фактична витрата»: rows without a cut count, each on its own day.</summary>
    private static async Task<Result<ProductionItemFabricResponse>> Use(WarehouseTestHarness workshop, int orderId,
        int itemId, int version, Guid operationId, params FabricIssueLineInput[] lines)
    {
        workshop.Db.ChangeTracker.Clear();
        var plan = await workshop.Db.FabricItemPlans.AsNoTracking().Where(x => x.ItemId == new ProductionItemId(itemId))
            .Select(x => x.Version).SingleOrDefaultAsync();
        return await new CreateFabricIssueHandler(workshop.Production, workshop.Db, workshop.StockChanges(),
                workshop.Pairs(), workshop.Operations(), workshop.Plans(), workshop.Reservations(), workshop.ItemFabric(),
                workshop.History())
            .Handle(new(Chief, orderId, itemId, new(operationId, version, plan, Day, null, null, lines)),
                CancellationToken.None);
    }

    private static async Task<(int OrderId, int ItemId, int Version)> Order(WarehouseTestHarness workshop)
    {
        var order = (await ProductionOrderHandlerTests.Create(workshop.Workshop, OrderManager,
            ProductionOrderHandlerTests.Input())).Value;
        return (order.Id, order.Items[0].Id, order.Version);
    }

    private static async Task SetNorm(WarehouseTestHarness workshop, decimal main)
    {
        var norm = await workshop.Workshop.Db.FabricNorms.SingleAsync();
        norm.Set(norm.Values with { TwoColorsMain = main }, new UserId(1), workshop.Workshop.Time.GetUtcNow());
        await workshop.Workshop.Db.SaveChangesAsync();
    }

    private static async Task<ProductionItemFabricResponse> Card(WarehouseTestHarness workshop, int orderId, int itemId)
    {
        workshop.Db.ChangeTracker.Clear();
        return (await new GetProductionItemFabricHandler(workshop.Production, workshop.ItemFabric())
            .Handle(new(Chief, orderId, itemId), CancellationToken.None)).Value;
    }

    private static async Task<Result<ProductionItemFabricResponse>> Refresh(WarehouseTestHarness workshop, int orderId,
        int itemId, int version, int planVersion)
    {
        workshop.Db.ChangeTracker.Clear();
        return await new RefreshItemFabricPlanHandler(workshop.Production, workshop.Db, workshop.StockChanges(),
                workshop.Plans(), workshop.ItemFabric(), workshop.History())
            .Handle(new(Chief, orderId, itemId, new(version, planVersion)), CancellationToken.None);
    }

    private static async Task<FabricMovementRowResponse> IssueRow(WarehouseTestHarness workshop, int itemId)
    {
        workshop.Db.ChangeTracker.Clear();
        return (await new GetFabricMovementsHandler(workshop.Db, workshop.Reference)
                .Handle(new(Chief, 1, FabricMovementFilter.Issue, null, null, itemId), CancellationToken.None)).Value
            .Rows.OrderBy(x => x.Id).First();
    }

    private static MovementRevisions Revisions(WarehouseTestHarness workshop) =>
        new(workshop.Db, workshop.Operations(), workshop.Pairs());

    private static async Task<Result<FabricStockOperationResponse>> Edit(WarehouseTestHarness workshop,
        FabricMovementRowResponse row, decimal meters, string? fabricCode = null, string? color = null,
        DateOnly? date = null)
    {
        workshop.Db.ChangeTracker.Clear();
        return await new EditFabricMovementHandler(workshop.StockChanges(), workshop.Pairs(),
                workshop.Operations(), Revisions(workshop), workshop.Colors())
            .Handle(new(Chief, row.Id, new(Guid.NewGuid(), row.Revision, date ?? row.OperationDate, meters, null,
                fabricCode, color, null, null, null, "Перевірили розкрій")), CancellationToken.None);
    }
}
