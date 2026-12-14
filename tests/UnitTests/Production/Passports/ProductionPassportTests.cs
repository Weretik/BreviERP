using Ardalis.Result;
using Production.Api.DependencyInjection;
using Production.Application.Abstractions.Sales;
using Production.Application.Features.Orders.Commands.ImportProductionOrders;
using Production.Application.Features.Orders.Commands.ImportProductionOrders.Rows;
using Production.Application.Features.Files.Shared;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Passports.Queries.GetProductionItemPassport;
using Production.Application.Features.Passports.Queries.GetProductionOrderPassports;
using Production.Application.Features.Passports.Shared;
using UnitTests.Production.Orders;
using UnitTests.TestSupport;

namespace UnitTests.Production.Passports;

/// <summary>«Друк завдання + паспорт моделі» (PRD-012, PRD-D73).</summary>
public sealed class ProductionPassportTests
{
    private static readonly ProductionActor Admin = new(1, true, false, false);
    private static readonly ProductionActor Manager = new(2, false, true, false);

    [Test]
    public async Task Items_list_their_passports_and_the_pdf_comes_through_the_api()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        workshop.Models.Passports[5] = new ProductionModelPassport("ВІОЛ 246 — паспорт моделі.pdf", "https://cdn.test/viol.pdf", 2);
        var order = (await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input())).Value;

        var list = await List(workshop, order.Id);
        var pdf = await Content(workshop, order.Id, order.Items[0].Id);

        Assert.Multiple(() =>
        {
            Assert.That(list.Value.Items.Single().HasPassport, Is.True);
            Assert.That(list.Value.Items.Single().PageCount, Is.EqualTo(2));
            Assert.That(list.Value.Items.Single().ModelName, Is.EqualTo("Куртка «Віол»"));
            Assert.That(pdf.Value.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(pdf.Value.Content, Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(workshop.Files.Downloaded, Is.EqualTo(new[] { "https://cdn.test/viol.pdf" }));
        });
    }

    [Test]
    public async Task A_model_without_a_passport_is_named_and_its_pdf_is_not_found()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        var order = (await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input())).Value;

        var list = await List(workshop, order.Id);
        var pdf = await Content(workshop, order.Id, order.Items[0].Id);
        var unknown = await List(workshop, order.Id + 100);

        Assert.Multiple(() =>
        {
            Assert.That(list.Value.Items.Single().HasPassport, Is.False);
            Assert.That(pdf.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(pdf.Errors, Does.Contain(ProductionPassports.Missing));
            Assert.That(unknown.Status, Is.EqualTo(ResultStatus.NotFound));
        });
    }

    [Test]
    public async Task An_order_moved_from_the_old_workshop_finds_the_model_by_its_code()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        workshop.Models.Models.Add(new ProductionModel("MOD-052", "Куртка «Віол»", true, 5));
        workshop.Models.Passports[5] = new ProductionModelPassport("ВІОЛ.pdf", "https://cdn.test/viol.pdf", 1);
        var imported = await new ImportProductionOrdersHandler(workshop.Db, workshop.Staff, workshop.Time,
                new BuildingBlocks.Infrastructure.DomainEvents.DomainEventSuppression())
            .Handle(new(Admin, [new ProductionOrderImportRow("old-1", 61, "27-10-2026", "Геофізика", "anastasia@brevi.ua",
                "Анастасія", "New", new DateOnly(2026, 10, 9), null,
                [new ProductionItemImportRow("mod-052", "Куртка «Віол»", "FAB-023", "Грета", 343.25m,
                    ProductionOrderHandlerTests.Details(3))])], false), CancellationToken.None);
        Assert.That(imported.IsSuccess, Is.True, string.Join("; ", imported.Errors));
        var orderId = workshop.Db.Orders.Single().Id.Value;

        var list = await List(workshop, orderId);

        Assert.That(list.Value.Items.Single().HasPassport, Is.True);
    }

    [Test]
    public void Operations_are_in_the_contract_behind_the_orders_page()
    {
        var endpoints = MappedEndpoints.Of(app => app.MapProductionEndpoints(), "ProductionPassports").ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(endpoints.Select(x => x.Name),
                Is.EquivalentTo(new[] { "getProductionOrderPassports", "getProductionItemPassport" }));
            Assert.That(endpoints.SelectMany(x => x.Policies).Distinct(), Is.EqualTo(new[] { "access:production-orders" }));
            Assert.That(ApiContract.OperationIds, Is.SupersetOf(endpoints.Select(x => x.Name)));
        });
    }

    private static async Task<Result<ProductionOrderPassportsResponse>> List(ProductionTestHarness workshop, int orderId) =>
        await new GetProductionOrderPassportsHandler(workshop.Db, new ProductionPassports(workshop.Models))
            .Handle(new(orderId), CancellationToken.None);

    private static async Task<Result<ProductionFileContent>> Content(
        ProductionTestHarness workshop, int orderId, int itemId) =>
        await new GetProductionItemPassportHandler(workshop.Db, new ProductionPassports(workshop.Models), workshop.Files)
            .Handle(new(orderId, itemId), CancellationToken.None);
}
