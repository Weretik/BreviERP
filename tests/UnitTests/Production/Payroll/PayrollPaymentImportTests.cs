using BuildingBlocks.Domain.Identifiers.People;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Payroll.Commands.ClosePayrollMonth;
using Production.Application.Features.Payroll.Commands.CreatePayrollAdjustment;
using Production.Application.Features.Payroll.Commands.ImportPayrollPayments;
using Production.Application.Features.Payroll.Queries.GetPayrollMonth;
using Production.Application.Features.Payroll.Shared;
using Production.Application.Features.Payroll.Shared.Month;
using Production.Application.Features.Reports.Shared;
using Production.Domain.Staff;
using UnitTests.Production.Orders;

namespace UnitTests.Production.Payroll;

/// <summary>Payments of the old «Цех» move with their history and are not owed again (PRD-D79).</summary>
public sealed class PayrollPaymentImportTests
{
    private static readonly ProductionActor Admin = new(1, true, false, false);
    private static readonly ProductionActor Chief = new(4, false, false, true);
    private const string October = "2026-10";

    [Test]
    public async Task Old_payments_move_once_with_their_history_and_leave_nothing_due()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        var employee = await Employee(workshop);
        await new CreatePayrollAdjustmentHandler(workshop.Db, Changes(workshop))
            .Handle(new(Admin, October, new(employee.Id.Value, 1000m, "Премія")), CancellationToken.None);
        PayrollPaymentImportRow[] rows =
        [
            new("old-1", " андреева ", October, new DateOnly(2026, 10, 15), "Advance", 400m, "Аванс", null, null, null),
            new("old-2", "Андреева", null, new DateOnly(2026, 10, 31), "Card", 600m, null, null, null, null)
        ];

        var forbidden = await Import(workshop, Chief, rows, dryRun: false);
        var preview = await Import(workshop, Admin, rows, dryRun: true);
        var afterPreview = await Month(workshop);
        var imported = await Import(workshop, Admin, rows, dryRun: false);
        var repeat = await Import(workshop, Admin, rows, dryRun: false);
        var month = await Month(workshop);

        Assert.Multiple(() =>
        {
            Assert.That(forbidden.Status, Is.EqualTo(Ardalis.Result.ResultStatus.Forbidden));
            Assert.That((preview.Value.DryRun, preview.Value.Created), Is.EqualTo((true, 2)));
            Assert.That(afterPreview.Payments, Is.Empty, "a preview saves nothing");
            Assert.That((imported.Value.DryRun, imported.Value.Created, imported.Value.Errors), Is.EqualTo((false, 2, 0)));
            Assert.That(imported.Value.Lines.Select(x => x.Month), Is.All.EqualTo(October), "the month comes from the paid date when not given");
            Assert.That((repeat.Value.Created, repeat.Value.Unchanged), Is.EqualTo((0, 2)), "a repeat moves nothing twice");
            Assert.That(month.Payments, Has.Count.EqualTo(2));
            Assert.That(month.Payments.Select(x => x.CreatedByName), Is.All.EqualTo("Перенесення зі старого «Цеху»"));
            Assert.That(month.Payments.Select(x => x.PaidOn), Is.EquivalentTo(new[] { new DateOnly(2026, 10, 15), new DateOnly(2026, 10, 31) }));
            Assert.That((month.Totals.Paid, month.Totals.Due), Is.EqualTo((1000m, 0m)), "what was paid is not owed again");
        });
    }

    [Test]
    public async Task One_bad_row_saves_nothing_and_says_why()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        await Employee(workshop);
        PayrollPaymentImportRow[] rows =
        [
            new("old-1", "Андреева", October, new DateOnly(2026, 10, 15), null, 400m, null, null, null, null),
            new("old-2", "Невідома", October, new DateOnly(2026, 10, 15), null, 100m, null, null, null, null),
            new("old-3", "Андреева", "2027-01", new DateOnly(2026, 10, 15), null, 100m, null, null, null, null)
        ];

        var result = await Import(workshop, Admin, rows, dryRun: false);
        var month = await Month(workshop);

        Assert.Multiple(() =>
        {
            Assert.That((result.Value.DryRun, result.Value.Errors), Is.EqualTo((true, 2)));
            Assert.That(result.Value.Lines.Select(x => x.Action), Is.EqualTo(new[] { "created", "error", "error" }));
            Assert.That(result.Value.Lines[1].Error, Does.Contain("Працівника немає"));
            Assert.That(month.Payments, Is.Empty, "all or nothing");
        });
    }

    [Test]
    public async Task A_closed_month_takes_no_old_payments()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        await Employee(workshop);
        await new ClosePayrollMonthHandler(Changes(workshop), Sheets(workshop),
                new WorkshopReports(workshop.Db, Sheets(workshop), workshop.Fabrics, workshop.Stock))
            .Handle(new(Admin, October), CancellationToken.None);

        var result = await Import(workshop, Admin,
            [new("old-1", "Андреева", October, new DateOnly(2026, 10, 15), null, 400m, null, null, null, null)], dryRun: false);

        Assert.That(result.Value.Lines.Single().Action, Is.EqualTo("error"));
    }

    private static async Task<WorkshopEmployee> Employee(ProductionTestHarness workshop)
    {
        var employee = WorkshopEmployee.Create("Андреева", "Швачка", new UserId(1), workshop.Time.GetUtcNow()).Value;
        workshop.Db.Employees.Add(employee);
        await workshop.Db.SaveChangesAsync();
        return employee;
    }

    private static async Task<Ardalis.Result.Result<PayrollPaymentImportResult>> Import(ProductionTestHarness workshop,
        ProductionActor actor, IReadOnlyList<PayrollPaymentImportRow> rows, bool dryRun) =>
        await new ImportPayrollPaymentsHandler(workshop.Db, workshop.Time)
            .Handle(new(actor, rows, dryRun), CancellationToken.None);

    private static async Task<PayrollMonthResponse> Month(ProductionTestHarness workshop) =>
        (await new GetPayrollMonthHandler(Changes(workshop)).Handle(new(Admin, October), CancellationToken.None)).Value;

    private static PayrollSheets Sheets(ProductionTestHarness workshop) => new(workshop.Db, workshop.Parameters);

    private static PayrollChanges Changes(ProductionTestHarness workshop) =>
        new(workshop.Db, workshop.Staff, Sheets(workshop), workshop.Time);
}
