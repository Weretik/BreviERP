using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Work.Commands.CreateProductionWork;
using Production.Application.Features.Work.Shared;
using Production.Domain.Staff;
using Production.Domain.Work;
using Production.Infrastructure.Persistence;
using UnitTests.Production.Orders;

namespace UnitTests.Production.Work;

/// <summary>Work never goes beyond the pieces left unless it is marked over plan, also for two people at once (PRD-D35).</summary>
public sealed class ProductionWorkLimitTests
{
    private static readonly ProductionActor Manager = new(2, false, true, false);
    private static readonly ProductionActor Chief = new(4, false, false, true);
    private static readonly DateOnly Day = new(2026, 11, 4);

    [Test]
    public void Left_is_counted_by_kind_and_never_below_zero()
    {
        var done = new WorkDone(Sewn: 6, Cut: 12);

        Assert.Multiple(() =>
        {
            Assert.That(done.Left(ProductionWorkKind.Sewing, 10), Is.EqualTo(4));
            Assert.That(done.Left(ProductionWorkKind.Cutting, 10), Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Over_plan_work_is_recorded_apart_and_only_when_marked()
    {
        using var workshop = Workshop(out var employeeId);
        var (orderId, itemId) = await OrderAsync(workshop);

        var over = await Record(workshop, workshop.Db, orderId, itemId, new(employeeId, "Sewing", 5, Day, true, "Запас", null));
        var sewn = await Record(workshop, workshop.Db, orderId, itemId, new(employeeId, "Sewing", 3, Day, false, null, null));
        var unmarked = await Record(workshop, workshop.Db, orderId, itemId, new(employeeId, "Sewing", 1, Day, false, null, null));
        var marked = await Record(workshop, workshop.Db, orderId, itemId, new(employeeId, "Sewing", 1, Day, true, "Заміна браку", null));

        Assert.Multiple(() =>
        {
            Assert.That(over.Value.Sewn, Is.EqualTo(0), "over-plan work does not take the pieces left");
            Assert.That(sewn.Value.Sewn, Is.EqualTo(3));
            Assert.That(unmarked.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(unmarked.Errors.Single(), Does.StartWith("Усі 3 шт. позиції вже пошито."));
            Assert.That(marked.Value.Rows, Has.Count.EqualTo(3));
        });
    }

    /// <summary>The days are in different payroll months, so only the order guards the pieces left.</summary>
    [Test]
    public async Task Two_people_at_once_cannot_take_the_same_pieces()
    {
        using var workshop = Workshop(out var employeeId);
        var (orderId, itemId) = await OrderAsync(workshop);
        await Record(workshop, workshop.Db, orderId, itemId, new(employeeId, "Sewing", 1, Day.AddMonths(-1), false, null, null));
        var before = await VersionAsync(workshop, orderId);
        await using var second = workshop.OtherRequest(new BeforeSave(async () =>
        {
            await using var first = workshop.OtherRequest();
            var won = await Record(workshop, first, orderId, itemId, new(employeeId, "Sewing", 2, Day, false, null, null));
            Assert.That(won.IsSuccess, Is.True);
        }));

        var lost = await Record(workshop, second, orderId, itemId,
            new(employeeId, "Sewing", 2, Day.AddMonths(-1), false, null, null));

        await using var check = workshop.OtherRequest();
        Assert.Multiple(() =>
        {
            Assert.That(lost.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(lost.Errors.Single(), Does.Contain("Перевірте залишок"));
            Assert.That(check.Work.Sum(x => x.Quantity), Is.EqualTo(3));
        });
        Assert.That(await VersionAsync(workshop, orderId), Is.EqualTo(before), "open order forms stay valid");
    }

    private static async Task<int> VersionAsync(ProductionTestHarness workshop, int orderId)
    {
        await using var db = workshop.OtherRequest();
        return await db.Orders.Where(x => x.Id == new ProductionOrderId(orderId)).Select(x => x.Version).SingleAsync();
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

    private static async Task<(int OrderId, int ItemId)> OrderAsync(ProductionTestHarness workshop)
    {
        var order = (await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input())).Value;
        return (order.Id, order.Items[0].Id);
    }

    private static async Task<Result<ProductionItemWorkResponse>> Record(ProductionTestHarness workshop,
        ProductionDbContext db, int orderId, int itemId, CreateProductionWorkInput input) =>
        await new CreateProductionWorkHandler(db, workshop.Staff, workshop.WorkCards(db), workshop.Time)
            .Handle(new(Chief, orderId, itemId, input), CancellationToken.None);

    /// <summary>Runs another request once, between the check and the save of this one.</summary>
    private sealed class BeforeSave(Func<Task> other) : SaveChangesInterceptor
    {
        private bool _done;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_done)
            {
                _done = true;
                await other();
            }

            return result;
        }
    }
}
