using BuildingBlocks.Domain.Identifiers.Products;
using Crm.Application.Features.Quotes.Shared;
using Crm.Application.Features.Quotes.Shared.Validation;
using Crm.Domain.Quotes.Enums;
using Crm.Domain.Quotes.Items;
using Crm.Domain.Quotes.ValueObjects;

namespace UnitTests.Crm.Quotes.Decorations;

/// <summary>QTE-001 R-37 and R-02: the decoration row and the decoration included in a product price.</summary>
[TestFixture]
public sealed class QuoteDecorationRulesTests
{
    private static readonly QuotePriceInput Shown = new(true, null);

    internal static QuoteItemInput DecorationInput(string kind = "Print", int? quantity = 50, decimal price = 45.5m) =>
        new(null, "Decoration", null, null, "Логотип на спині", null, null, [], null,
            Decoration: new QuoteDecorationInput(kind, quantity, price));

    private static QuoteItem PpeItem() => QuoteItem.Create(0, QuoteItemKind.Ppe, new ProductId(20),
        new QuoteItemTexts("PPE-1", "Рукавиці", null, null, null, null, null, null),
        [QuoteItemOption.Create(0, null, null, "Ціна", null, false, new QuotePrice(100m, null, true),
            new QuotePrice(90m, null, true), new QuotePrice(80m, null, true), DateTimeOffset.UnixEpoch)]);

    [Test]
    public void DecorationRowNeedsNoQuantity()
    {
        var row = QuoteDecorationRow.Create(QuoteDecorationKind.Embroidery, null, 85m);

        Assert.That(row.IsSuccess, Is.True);
        Assert.That(row.Value.Quantity, Is.Null);
        Assert.That(row.Value.UnitPrice, Is.EqualTo(85m));
    }

    [Test]
    public void DecorationItemWithoutQuantityKeepsItsRow()
    {
        var item = QuoteItem.DecorationItem(0, QuoteDecorationRow.Create(QuoteDecorationKind.Embroidery, null, 85m).Value,
            "Вишивка", null);

        Assert.That(item.Decoration, Is.Not.Null);
        Assert.That(item.ShowsPositivePrice, Is.True);
    }

    [TestCase(0, 10)]
    [TestCase(5, 0)]
    [TestCase(5, 10.555)]
    public void DecorationRowRefusesAWrongQuantityOrPrice(int quantity, decimal price)
    {
        var row = QuoteDecorationRow.Create(QuoteDecorationKind.Print, quantity, price);

        Assert.That(row.IsFailure, Is.True);
    }

    [Test]
    public void IncludedDecorationAddsBothCostsToEveryClientPrice()
    {
        var item = PpeItem();

        var included = QuoteIncludedDecoration.Create(30m, 12.5m).Value;
        var applied = item.Include(included);

        Assert.That(applied.IsSuccess, Is.True);
        Assert.That(item.Included.PerUnit, Is.EqualTo(42.5m));
        Assert.That(item.ClientAmount(item.Options[0].Retail), Is.EqualTo(142.5m));
        Assert.That(item.ClientAmount(item.Options[0].Large), Is.EqualTo(122.5m));
    }

    [Test]
    public void IncludedDecorationCannotBeNegative()
    {
        Assert.That(QuoteIncludedDecoration.Create(-1m, null).IsFailure, Is.True);
        Assert.That(QuoteIncludedDecoration.Create(0m, null).IsSuccess, Is.True);
    }

    [Test]
    public void DecorationRowCannotIncludeAnotherDecoration()
    {
        var row = QuoteDecorationRow.Create(QuoteDecorationKind.Embroidery, 10, 20m).Value;
        var item = QuoteItem.DecorationItem(0, row, "Вишивка", null);

        var applied = item.Include(QuoteIncludedDecoration.Create(5m, null).Value);

        Assert.That(applied.IsFailure, Is.True);
        Assert.That(item.Included.IsEmpty, Is.True);
    }

    [Test]
    public void DecorationItemShowsItsSumAndKeepsItInACopy()
    {
        var row = QuoteDecorationRow.Create(QuoteDecorationKind.Print, 3, 10m).Value;
        var item = QuoteItem.DecorationItem(0, row, "Нанесення", "Шовкографія у 2 кольори");

        var copy = item.Copy();

        Assert.That(item.ShowsPositivePrice, Is.True);
        Assert.That(item.Options, Is.Empty);
        Assert.That(copy.Decoration, Is.EqualTo(item.Decoration));
        Assert.That(copy.Kind, Is.EqualTo(QuoteItemKind.Decoration));
    }

    [Test]
    public void CopyKeepsTheIncludedDecoration()
    {
        var item = PpeItem();
        item.Include(QuoteIncludedDecoration.Create(null, 15m).Value);

        Assert.That(item.Copy().Included, Is.EqualTo(item.Included));
    }

    [Test]
    public void ValidatorAcceptsADecorationRowWithoutPriceRows()
    {
        var result = new QuoteItemInputValidator().Validate(DecorationInput());

        Assert.That(result.IsValid, Is.True, string.Join(", ", result.Errors.Select(x => x.ErrorMessage)));
    }

    [Test]
    public void ValidatorAcceptsADecorationRowWithoutQuantity()
    {
        var result = new QuoteItemInputValidator().Validate(DecorationInput(quantity: null, price: 85m));

        Assert.That(result.IsValid, Is.True, string.Join(", ", result.Errors.Select(x => x.ErrorMessage)));
    }

    [Test]
    public void ValidatorRejectsADecorationRowWithoutPriceOrKind()
    {
        var missing = DecorationInput() with { Decoration = null };
        var unknown = DecorationInput(kind: "Sticker");
        var free = DecorationInput(price: 0);

        Assert.That(new QuoteItemInputValidator().Validate(missing).IsValid, Is.False);
        Assert.That(new QuoteItemInputValidator().Validate(unknown).IsValid, Is.False);
        Assert.That(new QuoteItemInputValidator().Validate(free).IsValid, Is.False);
    }

    [Test]
    public void ValidatorKeepsIncludedDecorationOffEmbroideryRows()
    {
        var embroidery = new QuoteItemInput(5, "Embroidery", null, null, null, null, null,
            [new QuoteOptionInput(7, null, false, Shown, Shown, Shown, null)],
            Included: new QuoteIncludedDecorationInput(10m, null));
        var ppe = new QuoteItemInput(null, "Ppe", 20, null, null, null, null,
            [new QuoteOptionInput(null, null, false, Shown, Shown, Shown, null)],
            Included: new QuoteIncludedDecorationInput(10m, 0m));

        Assert.That(new QuoteItemInputValidator().Validate(embroidery).IsValid, Is.False);
        Assert.That(new QuoteItemInputValidator().Validate(ppe).IsValid, Is.True);
    }
}
