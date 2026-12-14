using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Domain.Identifiers.People;
using Ardalis.Result;
using Production.Domain.Staff;
using Production.Application.Features.Orders.Commands.UpdateProductionOrder;
using Production.Application.Features.Orders.Queries.GetProductionOrderHistory;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Orders.Shared.Responses;
using Production.Application.Features.Payroll.Queries.GetPayrollEmployee;
using Production.Application.Features.Payroll.Shared;
using Production.Application.Features.Work.Commands.CreateProductionWork;
using Production.Application.Features.Work.Commands.RecalculateProductionWork;
using Production.Application.Features.Work.Queries.GetProductionItemWork;
using Production.Application.Features.Work.Shared;
using UnitTests.Production.Orders;

namespace UnitTests.Production.Work;

/// <summary>One rate for «Робота» and «Зарплата», «Перерахувати» in open months only (PRD-012, PRD-D71, PRD-D72).</summary>
public sealed class ProductionWorkRateTests
{
    private static readonly ProductionActor Admin = new(1, true, false, false);
    private static readonly ProductionActor Manager = new(2, false, true, false);
    private static readonly ProductionActor Chief = new(4, false, false, true);
    private static readonly DateOnly November = new(2026, 11, 4);
    private static readonly DateOnly October = new(2026, 10, 20);

    [Test]
    public async Task Payroll_pays_the_rate_of_the_record_until_it_is_recalculated()
    {
        using var workshop = Workshop(out var seamstress);
        var order = (await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input())).Value;
        var item = order.Items[0];
        await Record(workshop, order.Id, item.Id, new(seamstress, "Sewing", 2, November, false, null, null));
        await ChangeRate(workshop, order, 300m);

        var stale = await ItemWork(workshop, Chief, order.Id, item.Id);
        var before = await Employee(workshop, seamstress, "2026-11");
        var recalculated = await Recalculate(workshop, Chief, order.Id, item.Id);
        var after = await Employee(workshop, seamstress, "2026-11");
        var repeat = await Recalculate(workshop, Chief, order.Id, item.Id);
        var history = (await new GetProductionOrderHistoryHandler(workshop.Db)
            .Handle(new(order.Id), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(stale.Value.StaleRateRows, Is.EqualTo(1));
            Assert.That(stale.Value.CanRecalculate, Is.True);
            Assert.That(stale.Value.Rows.Single().Rate, Is.EqualTo(343.25m));
            Assert.That(before.Value.Work.Single().Rate, Is.EqualTo(343.25m), "the same rate as «Робота» shows");
            Assert.That(before.Value.Work.Single().Amount, Is.EqualTo(686.50m));
            Assert.That(recalculated.IsSuccess, Is.True, string.Join("; ", recalculated.Errors));
            Assert.That(recalculated.Value.Rows.Single().Rate, Is.EqualTo(300m));
            Assert.That(recalculated.Value.StaleRateRows, Is.Zero);
            Assert.That(after.Value.Work.Single().Amount, Is.EqualTo(600m));
            Assert.That(repeat.IsSuccess, Is.True);
            Assert.That(history.Count(x => x.Field == "Роботу перераховано"), Is.EqualTo(1), "a repeat changes nothing");
            Assert.That(history.Single(x => x.Field == "Роботу перераховано").After, Is.EqualTo("300.00 грн"));
        });
    }

    [Test]
    public async Task A_closed_month_keeps_its_rate()
    {
        using var workshop = Workshop(out var seamstress);
        var order = (await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input())).Value;
        var item = order.Items[0];
        await Record(workshop, order.Id, item.Id, new(seamstress, "Cutting", 1, October, false, null, null));
        await Record(workshop, order.Id, item.Id, new(seamstress, "Sewing", 1, November, false, null, null));
        var closed = await workshop.Db.PayrollMonths.SingleAsync(x => x.Month == new DateOnly(2026, 10, 1));
        closed.Close("{}", "{}", "Власниця", workshop.Time.GetUtcNow());
        await workshop.Db.SaveChangesAsync();
        await ChangeRate(workshop, order, 300m);

        var stale = await ItemWork(workshop, Chief, order.Id, item.Id);
        var recalculated = await Recalculate(workshop, Admin, order.Id, item.Id);

        Assert.Multiple(() =>
        {
            Assert.That(stale.Value.StaleRateRows, Is.EqualTo(1));
            Assert.That(stale.Value.ClosedRateRows, Is.EqualTo(1));
            Assert.That(recalculated.Value.Rows.Single(x => x.WorkDate == October).Rate, Is.EqualTo(343.25m));
            Assert.That(recalculated.Value.Rows.Single(x => x.WorkDate == November).Rate, Is.EqualTo(300m));
            Assert.That(recalculated.Value.ClosedRateRows, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task A_manager_cannot_recalculate()
    {
        using var workshop = Workshop(out _);
        var order = (await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input())).Value;

        var refused = await Recalculate(workshop, Manager, order.Id, order.Items[0].Id);

        Assert.That(refused.Status, Is.EqualTo(ResultStatus.Forbidden));
    }

    private static ProductionTestHarness Workshop(out int employeeId)
    {
        var workshop = ProductionOrderHandlerTests.Workshop();
        var employee = WorkshopEmployee.Create("Андреева", "Швачка", new UserId(1), workshop.Time.GetUtcNow()).Value;
        workshop.Db.Employees.Add(employee);
        workshop.Db.SaveChanges();
        employeeId = employee.Id.Value;
        return workshop;
    }

    private static async Task ChangeRate(ProductionTestHarness workshop, ProductionOrderResponse order, decimal rate)
    {
        var current = await workshop.Db.Orders.AsNoTracking().SingleAsync(x => x.Id == new BuildingBlocks.Domain.Identifiers.Orders.ProductionOrderId(order.Id));
        var updated = await new UpdateProductionOrderHandler(workshop.Db, workshop.Staff, workshop.Cards(),
                workshop.EmbroideryLinks(), workshop.Colors(), workshop.Time)
            .Handle(new(Chief, order.Id, new UpdateProductionOrderInput(current.Version, order.ClientName, order.OrderDate,
                null, [new(order.Items[0].Id, ProductionOrderHandlerTests.Details(3), rate)])), CancellationToken.None);
        Assert.That(updated.IsSuccess, Is.True, string.Join("; ", updated.Errors));
    }

    private static async Task Record(ProductionTestHarness workshop, int orderId, int itemId,
        CreateProductionWorkInput input)
    {
        var recorded = await new CreateProductionWorkHandler(workshop.Db, workshop.Staff, new WorkCards(workshop.Db),
            workshop.Time).Handle(new(Chief, orderId, itemId, input), CancellationToken.None);
        Assert.That(recorded.IsSuccess, Is.True, string.Join("; ", recorded.Errors));
    }

    private static async Task<Result<ProductionItemWorkResponse>> ItemWork(ProductionTestHarness workshop,
        ProductionActor actor, int orderId, int itemId) =>
        await new GetProductionItemWorkHandler(workshop.Db, new WorkCards(workshop.Db))
            .Handle(new(actor, orderId, itemId), CancellationToken.None);

    private static async Task<Result<ProductionItemWorkResponse>> Recalculate(ProductionTestHarness workshop,
        ProductionActor actor, int orderId, int itemId) =>
        await new RecalculateProductionWorkHandler(workshop.Db, workshop.Staff, new WorkCards(workshop.Db), workshop.Time)
            .Handle(new(actor, orderId, itemId), CancellationToken.None);

    private static async Task<Result<PayrollEmployeeResponse>> Employee(ProductionTestHarness workshop, int employeeId,
        string month) =>
        await new GetPayrollEmployeeHandler(new PayrollSheets(workshop.Db, workshop.Parameters))
            .Handle(new(Admin, month, employeeId), CancellationToken.None);
}
