using Ardalis.Result;
using FluentValidation.TestHelper;
using Microsoft.Extensions.Logging.Abstractions;
using Production.Api.DependencyInjection;
using Production.Application.Features.Files.Queries.GetProductionFileContent;
using Production.Application.Features.Files.Queries.GetProductionFiles;
using Production.Application.Features.Orders.Commands.DeleteProductionOrderFile;
using Production.Application.Features.Orders.Commands.UploadProductionOrderFile;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Orders.Shared.Responses;
using UnitTests.TestSupport;

namespace UnitTests.Production.Orders;

/// <summary>
/// «Файли виробничих завдань» (CAT-020, 2026-12-09): every file of every task in one read-only list, found by its name or
/// the task number, photos apart from documents, and a PDF or picture read through the API for the viewer.
/// </summary>
public sealed class ProductionFilesListTests
{
    private static readonly ProductionActor Manager = new(2, false, true, false);

    [Test]
    public async Task Files_of_every_task_are_listed_newest_first_with_their_task_and_item()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        var first = await Order(workshop);
        var second = await Order(workshop);
        await Upload(workshop, first, first.Items[0].Id, "sizes", "Розміри.xlsx", "application/vnd.ms-excel");
        workshop.Time.Advance(TimeSpan.FromMinutes(1));
        await Upload(workshop, second, null, "photo", "Логотип.png", "image/png");

        var page = await List(workshop, new GetProductionFilesQuery(null, null, 1, 50));

        Assert.Multiple(() =>
        {
            Assert.That(page.Total, Is.EqualTo(2));
            Assert.That(page.Items.Select(x => x.Name), Is.EqualTo(new[] { "Логотип.png", "Розміри.xlsx" }));
            var sizes = page.Items[1];
            Assert.That(sizes.OrderId, Is.EqualTo(first.Id));
            Assert.That(sizes.OrderNumber, Is.EqualTo(first.Number));
            Assert.That(sizes.ItemId, Is.EqualTo(first.Items[0].Id));
            Assert.That(sizes.ItemPosition, Is.EqualTo(first.Items[0].Position));
            Assert.That(sizes.ItemName, Is.EqualTo(first.Items[0].ModelName));
            Assert.That(sizes.Kind, Is.EqualTo("Sizes"));
            Assert.That(sizes.Bytes, Is.EqualTo(3));
            Assert.That(sizes.CreatedByName, Is.Not.Empty);
            Assert.That(sizes.IsOldLink, Is.False);
            Assert.That(page.Items[0].ItemId, Is.Null, "a file of the whole task");
            Assert.That(page.Items[0].IsImage, Is.True);
            Assert.That(sizes.IsImage, Is.False);
        });
    }

    [Test]
    public async Task Search_finds_by_any_word_of_the_name_or_the_task_number_and_the_type_splits_photos_from_documents()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        var first = await Order(workshop);
        var second = await Order(workshop);
        await Upload(workshop, first, null, "sizes", "Розміри куртки.pdf", "application/pdf");
        await Upload(workshop, second, null, "photo", "Макет.jpg", "image/jpeg");

        var byName = await List(workshop, new GetProductionFilesQuery("куртки РОЗМІРИ", null, 1, 50));
        var byNumber = await List(workshop, new GetProductionFilesQuery($"Ц-{second.Number:00000}", null, 1, 50));
        var byBareNumber = await List(workshop, new GetProductionFilesQuery(second.Number.ToString(), null, 1, 50));
        var photos = await List(workshop, new GetProductionFilesQuery(null, "image", 1, 50));
        var documents = await List(workshop, new GetProductionFilesQuery(null, "document", 1, 50));

        Assert.Multiple(() =>
        {
            Assert.That(byName.Items.Select(x => x.Name), Is.EqualTo(new[] { "Розміри куртки.pdf" }));
            Assert.That(byNumber.Items.Select(x => x.Name), Is.EqualTo(new[] { "Макет.jpg" }));
            Assert.That(byBareNumber.Items.Select(x => x.Name), Does.Contain("Макет.jpg"));
            Assert.That(photos.Items.Select(x => x.Name), Is.EqualTo(new[] { "Макет.jpg" }));
            Assert.That(documents.Items.Select(x => x.Name), Is.EqualTo(new[] { "Розміри куртки.pdf" }));
        });
    }

    [Test]
    public async Task A_deleted_file_is_not_listed_and_pages_count_the_rest()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        var order = await Order(workshop);
        var kept = await Upload(workshop, order, null, "extra", "Перший.pdf", "application/pdf");
        await Upload(workshop, order, null, "extra", "Другий.pdf", "application/pdf");
        var gone = await Upload(workshop, order, null, "extra", "Третій.pdf", "application/pdf");
        await new DeleteProductionOrderFileHandler(workshop.Db, workshop.Staff, workshop.Files, workshop.Cards(), workshop.Time,
                NullLogger<DeleteProductionOrderFileHandler>.Instance)
            .Handle(new(Manager, order.Id, gone.Files.Single(x => x.Name == "Третій.pdf").Id), CancellationToken.None);

        var page = await List(workshop, new GetProductionFilesQuery(null, null, 2, 1));

        Assert.Multiple(() =>
        {
            Assert.That(page.Total, Is.EqualTo(2));
            Assert.That(page.Items.Single().Name, Is.EqualTo("Перший.pdf"));
            Assert.That(kept.Files.Single().Name, Is.EqualTo("Перший.pdf"));
        });
    }

    [Test]
    public async Task A_pdf_or_picture_is_read_through_the_api_and_other_files_are_not()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        var order = await Order(workshop);
        var withPdf = await Upload(workshop, order, null, "sizes", "Розміри.pdf", "application/pdf");
        var withPage = await Upload(workshop, order, null, "extra", "page.html", "text/html");
        var pdf = withPdf.Files.Single(x => x.Name == "Розміри.pdf");
        var html = withPage.Files.Single(x => x.Name == "page.html");
        var handler = new GetProductionFileContentHandler(workshop.Db, workshop.Files);

        var read = await handler.Handle(new(pdf.Id), CancellationToken.None);
        var refused = await handler.Handle(new(html.Id), CancellationToken.None);
        var missing = await handler.Handle(new(9999), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(read.Value.Content, Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(read.Value.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(workshop.Files.Downloaded, Is.EqualTo(new[] { pdf.Url }));
            Assert.That(refused.Status, Is.EqualTo(ResultStatus.NotFound), "an HTML page never comes from the API origin");
            Assert.That(missing.Status, Is.EqualTo(ResultStatus.NotFound));
        });
    }

    [Test]
    public void The_query_is_checked_with_ukrainian_messages()
    {
        var result = new GetProductionFilesValidator().TestValidate(new GetProductionFilesQuery(new string('x', 201), "video", 0, 500));

        Assert.Multiple(() =>
        {
            result.ShouldHaveValidationErrorFor(x => x.Search);
            result.ShouldHaveValidationErrorFor(x => x.Type).WithErrorMessage("Тип файлу: image або document.");
            result.ShouldHaveValidationErrorFor(x => x.Page);
            result.ShouldHaveValidationErrorFor(x => x.PageSize);
            new GetProductionFileContentValidator().TestValidate(new GetProductionFileContentQuery(0))
                .ShouldHaveValidationErrorFor(x => x.Id);
        });
    }

    [Test]
    public void Operations_are_in_the_contract_with_their_policies()
    {
        var endpoints = MappedEndpoints.Of(app => app.MapProductionEndpoints(), "ProductionFiles").ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(endpoints.Select(x => x.Name), Is.EquivalentTo(new[] { "getProductionFiles", "getProductionFileContent" }));
            Assert.That(endpoints.Single(x => x.Name == "getProductionFiles").Policies, Does.Contain("access:production-files"));
            Assert.That(endpoints.Single(x => x.Name == "getProductionFileContent").Policies,
                Does.Contain("access:production-files|production-orders"));
            Assert.That(ApiContract.OperationIds, Is.SupersetOf(endpoints.Select(x => x.Name)));
        });
    }

    private static async Task<ProductionFilesPageResponse> List(ProductionTestHarness workshop, GetProductionFilesQuery query) =>
        (await new GetProductionFilesHandler(workshop.Db).Handle(query, CancellationToken.None)).Value;

    private static async Task<ProductionOrderResponse> Order(ProductionTestHarness workshop) =>
        (await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input())).Value;

    private static async Task<ProductionOrderResponse> Upload(ProductionTestHarness workshop, ProductionOrderResponse order,
        int? itemId, string kind, string name, string contentType)
    {
        await using var content = new MemoryStream([1, 2, 3]);
        return (await new UploadProductionOrderFileHandler(workshop.Db, workshop.Staff, workshop.Files, workshop.Cards(),
                workshop.Time)
            .Handle(new(Manager, order.Id, itemId, kind, content, name, contentType, 3), CancellationToken.None)).Value;
    }
}
