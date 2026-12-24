using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using Microsoft.EntityFrameworkCore;
using Production.Application.Abstractions;
using Production.Application.Features.Orders.Queries.GetProductionOrders;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Payroll.Queries.GetPayrollEmployee;
using Production.Application.Features.Payroll.Shared;
using Production.Application.Features.PayrollParameters.Shared;
using Production.Application.Features.Work.Commands.CreateProductionWork;
using Production.Application.Features.Work.Commands.VoidProductionWork;
using Production.Application.Features.Work.Queries.GetProductionItemWork;
using Production.Application.Features.Work.Queries.GetWorkLog;
using Production.Application.Features.Work.Shared;
using Production.Application.Features.Work.Shared.Figures;
using Production.Domain.Payroll;
using Production.Domain.Staff;
using Production.Domain.Work;
using UnitTests.Production.Orders;

namespace UnitTests.Production.Work;

/// <summary>«Робота» pays as «Зарплата» does (PRD-D81) and says what was made beyond the task (PRD-D82).</summary>
public sealed class ProductionWorkFiguresTests
{
    private static readonly ProductionActor Admin = new(1, true, false, false);
    private static readonly ProductionActor Manager = new(2, false, true, false);
    private static readonly ProductionActor Chief = new(4, false, false, true);
    private static readonly DateOnly Day = new(2026, 11, 4);

    [Test]
    public void Cutting_takes_its_share_once_and_is_rounded_at_the_end()
    {
        Assert.Multiple(() =>
        {
            Assert.That(PayrollCalculation.WorkAmount(ProductionWorkKind.Cutting, 9, 434.61m, 0.2174m), Is.EqualTo(850.36m));
            Assert.That(PayrollCalculation.WorkAmount(ProductionWorkKind.Sewing, 5, 115.70m, 0.2174m), Is.EqualTo(578.50m));
            Assert.That(PayrollCalculation.WorkAmount(ProductionWorkKind.Cutting, 9, 434.61m, null), Is.Zero);
        });
    }

    [Test]
    public async Task The_item_and_the_log_show_the_amounts_of_the_payroll()
    {
        using var workshop = Workshop(out var worker);
        var (orderId, itemId) = await OrderAsync(workshop);
        await Record(workshop, orderId, itemId, new(worker, "Cutting", 2, Day, false, null, null));
        await Record(workshop, orderId, itemId, new(worker, "Sewing", 1, Day, false, null, null));

        var work = await ItemWork(workshop, orderId, itemId);
        var log = (await new GetWorkLogHandler(workshop.Db, new WorkPay(workshop.Db, workshop.Parameters))
            .Handle(new(Chief, "2026-11", null, null), CancellationToken.None)).Value;
        var payroll = await Payroll(workshop, worker);

        var paid = payroll.Work.ToDictionary(x => x.WorkId, x => x.Amount);
        Assert.Multiple(() =>
        {
            Assert.That(work.Rows.Single(x => x.Kind == "Cutting").Amount, Is.EqualTo(149.25m), "2 × 343,25 × 21,74 %");
            Assert.That(work.Rows.ToDictionary(x => x.Id, x => x.Amount), Is.EquivalentTo(paid));
            Assert.That(log.Rows.ToDictionary(x => x.Id, x => x.Amount), Is.EquivalentTo(paid));
        });
    }

    [Test]
    public async Task A_closed_month_shows_the_amount_it_was_closed_with()
    {
        using var workshop = Workshop(out var worker);
        var (orderId, itemId) = await OrderAsync(workshop);
        await Record(workshop, orderId, itemId, new(worker, "Cutting", 2, Day, false, null, null));
        var kept = await new PayrollSheets(workshop.Db, workshop.Parameters)
            .ReadAsync(new DateOnly(2026, 11, 1), CancellationToken.None);
        var month = await workshop.Db.PayrollMonths.SingleAsync(x => x.Month == new DateOnly(2026, 11, 1));
        month.Close(PayrollSheets.Serialize(kept), "{}", "Власниця", workshop.Time.GetUtcNow());
        await workshop.Db.SaveChangesAsync();
        CuttingShare(workshop, 0.5m);

        var work = await ItemWork(workshop, orderId, itemId);

        Assert.That(work.Rows.Single().Amount, Is.EqualTo(149.25m));
    }

    [Test]
    public async Task Work_beyond_the_task_shows_in_the_item_and_in_the_list_of_the_workshop_only()
    {
        using var workshop = Workshop(out var worker);
        var (orderId, itemId) = await OrderAsync(workshop);
        await Record(workshop, orderId, itemId, new(worker, "Sewing", 2, Day, true, "Запас", null));
        var wrong = await Record(workshop, orderId, itemId, new(worker, "Cutting", 7, Day, true, "Зразок", null));
        await new VoidProductionWorkHandler(workshop.Db, workshop.Staff, workshop.WorkCards(), workshop.Time)
            .Handle(new(Chief, wrong.Rows.Single(x => x.Kind == "Cutting").Id, new("Помилка")), CancellationToken.None);

        var work = await ItemWork(workshop, orderId, itemId);
        var seen = await ListItem(workshop, Chief);
        var hidden = await ListItem(workshop, Manager);

        Assert.Multiple(() =>
        {
            Assert.That((work.OverPlanSewn, work.OverPlanCut), Is.EqualTo((2, 0)), "a cancelled record does not count");
            Assert.That(work.OverPlanReasons, Is.EqualTo(new[] { "Запас" }));
            Assert.That((seen.OverPlanSewn, seen.OverPlanCut), Is.EqualTo((2, 0)));
            Assert.That(seen.OverPlanReasons, Is.EqualTo(new[] { "Запас" }));
            Assert.That(hidden.OverPlanSewn, Is.Zero);
            Assert.That(hidden.OverPlanReasons, Is.Empty);
        });
    }

    [Test]
    public void An_old_excess_of_the_plan_counts_without_a_reason()
    {
        var over = WorkOverPlan.Of(10,
        [
            new(ProductionWorkKind.Sewing, 12, false, null),
            new(ProductionWorkKind.Sewing, 1, true, "Зразок"),
            new(ProductionWorkKind.Cutting, 10, false, null)
        ]);

        Assert.That((over.Sewn, over.Cut), Is.EqualTo((3, 0)));
        Assert.That(over.Reasons, Is.EqualTo(new[] { "Зразок" }));
    }

    private static ProductionTestHarness Workshop(out int employeeId)
    {
        var workshop = ProductionOrderHandlerTests.Workshop();
        var employee = WorkshopEmployee.Create("Андреева", "Швачка", new UserId(1), workshop.Time.GetUtcNow()).Value;
        workshop.Db.Employees.Add(employee);
        workshop.Db.SaveChanges();
        employeeId = employee.Id.Value;
        CuttingShare(workshop, 0.2174m);
        return workshop;
    }

    private static void CuttingShare(ProductionTestHarness workshop, decimal share)
    {
        workshop.Parameters.Values.Clear();
        workshop.Parameters.Values.Add(new PayrollParameterValue(PayrollParameterCodes.CuttingRate, "Крій", share, "%", null));
    }

    private static async Task<(int OrderId, int ItemId)> OrderAsync(ProductionTestHarness workshop)
    {
        var order = (await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input())).Value;
        return (order.Id, order.Items[0].Id);
    }

    private static async Task<ProductionItemWorkResponse> Record(ProductionTestHarness workshop, int orderId, int itemId,
        CreateProductionWorkInput input)
    {
        var recorded = await new CreateProductionWorkHandler(workshop.Db, workshop.Staff, workshop.WorkCards(),
            workshop.Time).Handle(new(Chief, orderId, itemId, input), CancellationToken.None);
        Assert.That(recorded.IsSuccess, Is.True, string.Join("; ", recorded.Errors));
        return recorded.Value;
    }

    private static async Task<ProductionItemWorkResponse> ItemWork(ProductionTestHarness workshop, int orderId, int itemId) =>
        (await new GetProductionItemWorkHandler(workshop.Db, workshop.WorkCards())
            .Handle(new(Chief, orderId, itemId), CancellationToken.None)).Value;

    private static async Task<PayrollEmployeeResponse> Payroll(ProductionTestHarness workshop, int employeeId) =>
        (await new GetPayrollEmployeeHandler(new PayrollSheets(workshop.Db, workshop.Parameters))
            .Handle(new(Admin, "2026-11", employeeId), CancellationToken.None)).Value;

    private static async Task<global::Production.Application.Features.Orders.Queries.GetProductionOrders.Results.ProductionOrderSummaryItem>
        ListItem(ProductionTestHarness workshop, ProductionActor actor) =>
        (await new GetProductionOrdersHandler(workshop.Db, workshop.Models, workshop.Customers, workshop.Time)
            .Handle(new GetProductionOrdersQuery(null, null, null, null) { SeesWork = actor.SeesWork },
                CancellationToken.None)).Value.Items.Single().Items[0];
}
