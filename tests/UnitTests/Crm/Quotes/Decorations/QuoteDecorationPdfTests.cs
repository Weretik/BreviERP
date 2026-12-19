using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Identifiers.Products;
using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Crm.Application.Features.Quotes.Shared;
using Crm.Application.Features.Quotes.Shared.Building;
using Crm.Application.Features.Quotes.Shared.Pdf;
using Crm.Domain.Quotes;
using Crm.Domain.Quotes.Enums;
using Crm.Domain.Quotes.Items;
using Crm.Domain.Quotes.Settings;
using Crm.Domain.Quotes.ValueObjects;
using Crm.Infrastructure.Integrations.Pdf;
using Microsoft.Extensions.Logging.Abstractions;

namespace UnitTests.Crm.Quotes.Decorations;

/// <summary>QTE-001 R-37–R-39: what the save builds and what the client sees in the PDF.</summary>
[TestFixture]
public sealed class QuoteDecorationPdfTests
{
    private static readonly QuotePerson Actor = new(new UserId(17), "Олена");
    private static readonly QuoteStaffContact Manager = new(new UserId(5), "Олена Петренко", "+38 050 000 00 00", "office@brevi.test");
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
    private static readonly QuotePriceInput Shown = new(true, null);

    private static QuoteItem Sewing(decimal? embroidery, decimal? print)
    {
        var item = QuoteItem.Create(0, QuoteItemKind.Sewing, new ProductId(10),
            new QuoteItemTexts("MOD-065", "Напівкомбінезон «Статус»", QuoteItemsBuilder.SewingSubtitle, null, null, null,
                "Зима", null),
            [QuoteItemOption.Create(0, new ArticleId(100), new FabricId(5), "Таслан", null, false,
                new QuotePrice(1000m, null, true), new QuotePrice(950m, null, true), new QuotePrice(900m, null, false),
                DateTimeOffset.UnixEpoch)]);
        item.Include(QuoteIncludedDecoration.Create(embroidery, print).Value);
        return item;
    }

    private static Quote QuoteOf(params QuoteItem[] items) =>
        Quote.Create(new QuoteNumber(2026, 12, 3), QuoteKind.Request, Actor,
            new QuoteHeader("Агро", null, "Олександр", "ТОВ «Агро»", null, null), items, Now).Value;

    private static QuoteItem Decoration() => QuoteItem.DecorationItem(1,
        QuoteDecorationRow.Create(QuoteDecorationKind.Print, 50, 45.5m).Value, QuoteDecorationItems.PrintName,
        "Логотип на спині");

    [Test]
    public async Task SaveBuildsADecorationRowAndIncludesDecorationInAProduct()
    {
        var catalog = new FakeQuoteCatalog().With(FakeQuoteCatalog.Ppe());
        var ppe = new QuoteItemInput(null, "Ppe", 20, null, null, null, null,
            [new QuoteOptionInput(null, null, false, Shown, Shown, Shown, null)],
            Included: new QuoteIncludedDecorationInput(25m, null));

        var result = await new QuoteItemsBuilder(catalog).BuildAsync(
            [ppe, QuoteDecorationRulesTests.DecorationInput()], [], Actor, Now, default);

        Assert.That(result.IsSuccess, Is.True, string.Join(",", result.ValidationErrors.Select(x => x.ErrorMessage)));
        var (product, row) = (result.Value[0], result.Value[1]);
        Assert.Multiple(() =>
        {
            Assert.That(product.Included.Embroidery, Is.EqualTo(25m));
            Assert.That(row.Kind, Is.EqualTo(QuoteItemKind.Decoration));
            Assert.That(row.Name, Is.EqualTo("Нанесення"));
            Assert.That(row.Decoration!.Value.Total, Is.EqualTo(2275m));
            Assert.That(row.Description, Is.EqualTo("Логотип на спині"));
        });
    }

    [TestCase(85, null, new[] { "У ціну виробу включено вишивку: 85 грн/шт." })]
    [TestCase(null, 20, new[] { "У ціну виробу включено шовкографію: 20 грн/шт." })]
    [TestCase(30, 20, new[] { "У ціну виробу включено вишивку: 30 грн/шт.", "У ціну виробу включено шовкографію: 20 грн/шт." })]
    [TestCase(0, null, new[] { "У ціну виробу включено вишивку" })]
    public void PdfShowsTheIncludedLinesWithPricesAndPricesWithTheDecoration(int? embroidery, int? print, string[] notes)
    {
        var model = QuotePdfModelBuilder.Build(QuoteOf(Sewing(embroidery, print)), QuoteSettingsDefaults.Content, Manager);

        var item = model.Items.Single();
        var extra = (embroidery ?? 0) + (print ?? 0);
        Assert.That(item.IncludedNotes, Is.EqualTo(notes));
        Assert.That(item.Options[0].Retail, Is.EqualTo(1000m + extra));
        Assert.That(item.Options[0].Wholesale, Is.EqualTo(950m + extra));
        Assert.That(item.Options[0].Large, Is.Null);
    }

    [Test]
    public void PdfShowsNameSeasonAndCodeButNotTheInternalKind()
    {
        var model = QuotePdfModelBuilder.Build(QuoteOf(Sewing(null, null)), QuoteSettingsDefaults.Content, Manager);

        var item = model.Items.Single();
        Assert.That(item.IncludedNotes, Is.Empty);
        Assert.That((item.Name, item.Season, item.Code), Is.EqualTo(("Напівкомбінезон «Статус»", "Зима", "MOD-065")));
        Assert.That(System.Text.Json.JsonSerializer.Serialize(model), Does.Not.Contain("Швейна продукція")
            .And.Not.Contain("готові варіанти"));
    }

    [Test]
    public void PdfShowsTheDecorationRowWithQuantityAndSum()
    {
        var model = QuotePdfModelBuilder.Build(QuoteOf(Sewing(null, null), Decoration()), QuoteSettingsDefaults.Content,
            Manager);

        var row = model.Items[1];
        Assert.That(row.Name, Is.EqualTo("Нанесення"));
        Assert.That(row.Decoration, Is.EqualTo(new QuotePdfDecorationRow(50, 45.5m, 2275m)));
        Assert.That(row.Options, Is.Empty);
    }

    [Test]
    public async Task RendersAPdfWithADecorationRowAndAnIncludedLine()
    {
        var model = QuotePdfModelBuilder.Build(QuoteOf(Sewing(30m, 20m), Decoration()), QuoteSettingsDefaults.Content,
            Manager);
        var renderer = new QuotePdfRenderer(new QuotePdfImageLoader(new HttpClient(), NullLogger<QuotePdfImageLoader>.Instance));

        var pdf = await renderer.RenderAsync(model, CancellationToken.None);

        Assert.That(System.Text.Encoding.ASCII.GetString(pdf, 0, 5), Is.EqualTo("%PDF-"));
        if (Environment.GetEnvironmentVariable("BREVI_QUOTE_PDF_OUT") is { Length: > 0 } path)
            await File.WriteAllBytesAsync(path, pdf);
    }
}
