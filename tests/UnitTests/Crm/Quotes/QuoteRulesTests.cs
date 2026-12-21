using BuildingBlocks.Domain.Identifiers.ReferenceData;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Quotes;
using Crm.Application.Features.Quotes.Commands.CreateQuote;
using Crm.Application.Features.Quotes.Queries.GetQuotes;
using Crm.Application.Features.Quotes.Shared;
using Crm.Application.Features.Quotes.Shared.Access;
using Crm.Domain.Quotes.Enums;
using Crm.Domain.Quotes.Items;
using Crm.Domain.Quotes.ValueObjects;

namespace UnitTests.Crm.Quotes;

public sealed class QuoteRulesTests
{
    private static readonly QuoteActor Manager = new(17, false);

    private static SaveQuoteInput Input(params QuoteItemInput[] items) =>
        new(0, "ТОВ «Агро»", null, null, null, null, null, items);

    private static QuoteOptionInput Option(long? articleId = null, decimal? manual = null) =>
        new(null, articleId, false, new QuotePriceInput(true, manual), new QuotePriceInput(true, null),
            new QuotePriceInput(true, null), null);

    [Test]
    public void OneOffSupplierNameIsTrimmedAndKeptOnCopy()
    {
        var item = QuoteItem.Create(0, QuoteItemKind.OneOffPpe, null,
            new QuoteItemTexts(null, "Каска", null, null, null, null, null, null, "  Спецтекстиль  "),
            [QuoteItemOption.Create(0, null, null, "Ціна", null, false, QuotePrice.Empty, QuotePrice.Empty, QuotePrice.Empty, null)]);

        Assert.Multiple(() =>
        {
            Assert.That(item.SupplierName, Is.EqualTo("Спецтекстиль"));
            Assert.That(item.Copy().SupplierName, Is.EqualTo("Спецтекстиль"));
        });
    }

    [Test]
    public void SupplierNameCannotBeLongerThanTheNameLimit()
    {
        var item = new QuoteItemInput(null, "OneOffPpe", null, "Каска", null, null, null, [Option(null, 10)],
            SupplierName: new string('я', QuoteLimits.NameMaxLength + 1));
        var errors = new CreateQuoteValidator().Validate(new CreateQuoteCommand(Manager, Input(item))).Errors
            .Select(x => x.PropertyName).ToArray();
        Assert.That(errors.Any(x => x.EndsWith(".SupplierName", StringComparison.Ordinal)), Is.True);
    }

    [Test]
    public void NumberIsSequenceMonthYear() =>
        Assert.That(new QuoteNumber(2026, 9, 37).ToString(), Is.EqualTo("37-9-2026"));

    [Test]
    public void ManualPriceCountsOnlyWhenItDiffersFromTheCatalog()
    {
        Assert.That(new QuotePrice(100, 100, true).IsManual, Is.False);
        Assert.That(new QuotePrice(100, 90, true).Amount, Is.EqualTo(90m));
        Assert.That(new QuotePrice(100, null, false).IsVisiblePositive, Is.False);
    }

    [Test]
    public void SewingPriceCannotBeTypedByHand()
    {
        var command = new CreateQuoteCommand(Manager,
            Input(new QuoteItemInput(null, "Sewing", 10, null, null, null, null, [Option(100, manual: 500)])));
        Assert.That(new CreateQuoteValidator().Validate(command).IsValid, Is.False);
    }

    [Test]
    public void OneOffPpeNeedsANameAndNoProduct()
    {
        var noName = new CreateQuoteCommand(Manager,
            Input(new QuoteItemInput(null, "OneOffPpe", null, " ", null, null, null, [Option(manual: 100)])));
        var withProduct = new CreateQuoteCommand(Manager,
            Input(new QuoteItemInput(null, "OneOffPpe", 5, "Каска", null, null, null, [Option(manual: 100)])));
        Assert.That(new CreateQuoteValidator().Validate(noName).IsValid, Is.False);
        Assert.That(new CreateQuoteValidator().Validate(withProduct).IsValid, Is.False);
    }

    [Test]
    public void PriceOutsideLimitsIsRejected()
    {
        var command = new CreateQuoteCommand(Manager,
            Input(new QuoteItemInput(null, "OneOffPpe", null, "Каска", null, null, null, [Option(manual: -1)])));
        Assert.That(new CreateQuoteValidator().Validate(command).IsValid, Is.False);
    }

    [Test]
    public void UnknownKindAndMissingNameAreRejected()
    {
        var command = new CreateQuoteCommand(Manager,
            new SaveQuoteInput(0, "", null, null, null, null, null,
                [new QuoteItemInput(null, "Gift", null, null, null, null, null, [Option()])]));
        var errors = new CreateQuoteValidator().Validate(command).Errors.Select(x => x.PropertyName).ToArray();
        Assert.That(errors, Does.Contain("Input.InternalName"));
        Assert.That(errors.Any(x => x.EndsWith(".Kind", StringComparison.Ordinal)), Is.True);
    }

    [Test]
    public void ValidCreateCommandPasses()
    {
        var command = new CreateQuoteCommand(Manager,
            Input(new QuoteItemInput(null, "Sewing", 10, null, null, null, null, [Option(100)])));
        Assert.That(new CreateQuoteValidator().Validate(command).IsValid, Is.True);
    }

    [Test]
    public void ListPageIsLimited() =>
        Assert.That(new GetQuotesValidator().Validate(new GetQuotesQuery(Manager, null, null, null, 1, 101)).IsValid,
            Is.False);

    [Test]
    public void ClientFilterNeedsARealPublicId() =>
        Assert.That(new GetQuotesValidator().Validate(new GetQuotesQuery(Manager, null, null, null,
            CustomerPublicId: Guid.Empty)).IsValid, Is.False);

    [Test]
    public void PeriodEndsNotBeforeItStarts() =>
        Assert.That(new GetQuotesValidator().Validate(new GetQuotesQuery(Manager, null, null, null,
            From: new DateOnly(2026, 11, 20), To: new DateOnly(2026, 11, 1))).IsValid, Is.False);

    [Test]
    public void ManagerAccessesOnlyOwnQuote()
    {
        var quote = Quote.Create(new QuoteNumber(2026, 11, 1), QuoteKind.Request, new QuotePerson(new UserId(5), "Інший"),
            new QuoteHeader("Клієнт", null, null, null, null, null), [], DateTimeOffset.UnixEpoch).Value;
        Assert.That(Manager.CanAccess(quote), Is.False);
        Assert.That(new QuoteActor(1, true).CanAccess(quote), Is.True);
        Assert.That(new QuoteActor(5, false).CanAccess(quote), Is.True);
    }

    private static readonly QuoteCustomer ClientSeven =
        new(new CustomerId(7), Guid.Parse("8a6f4bd2-2f0e-4e7f-9d3f-6f0a3e1c2b77"));

    [Test]
    public void HeaderLinksBothIdsOfTheChosenClientOrNone()
    {
        var quote = Quote.Create(new QuoteNumber(2026, 11, 3), QuoteKind.Request, new QuotePerson(new UserId(1), "Олена"),
            new QuoteHeader("Клієнт", ClientSeven, null, null, null, null), [], DateTimeOffset.UnixEpoch).Value;
        Assert.That((quote.CustomerId, quote.CustomerPublicId), Is.EqualTo((ClientSeven.Id, ClientSeven.PublicId)));

        quote.Update(new QuoteHeader("Інший запит", null, null, null, null, null), [], DateTimeOffset.UnixEpoch);
        Assert.Multiple(() =>
        {
            Assert.That(quote.CustomerId, Is.Null);
            Assert.That(quote.CustomerPublicId, Is.Null);
            Assert.That(quote.Customer, Is.Null);
        });
    }

    [Test]
    public void A_production_order_links_the_quote_to_the_chosen_card_and_its_name()
    {
        var by = new QuotePerson(new UserId(1), "Олена");
        var quote = Quote.Create(new QuoteNumber(2026, 12, 3), QuoteKind.Request, by,
            new QuoteHeader("Геофізика вручну", null, "Іван", "Геофізика вручну", null, null), [], DateTimeOffset.UnixEpoch).Value;
        var version = quote.Version;

        var changed = quote.LinkCustomer(ClientSeven, "ТОВ «Геофізика»", by, DateTimeOffset.UnixEpoch);

        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.True);
            Assert.That(quote.Customer, Is.EqualTo(ClientSeven));
            Assert.That((quote.InternalName, quote.CompanyName), Is.EqualTo(("ТОВ «Геофізика»", "ТОВ «Геофізика»")));
            Assert.That(quote.RecipientName, Is.EqualTo("Іван"), "the recipient stays");
            Assert.That(quote.Version, Is.EqualTo(version + 1));
            Assert.That(quote.NewEvents.Last().Details, Does.Contain("Геофізика вручну → ТОВ «Геофізика»"));
        });
        Assert.That(quote.LinkCustomer(ClientSeven, "ТОВ «Геофізика»", by, DateTimeOffset.UnixEpoch), Is.False,
            "the same card again changes nothing");
        Assert.That(quote.Version, Is.EqualTo(version + 1));
    }

    [Test]
    public void CopyKeepsManualPricesAndCompositionButNotTheStatus()
    {
        var option = QuoteItemOption.Create(0, null, new FabricId(5), "Саржа", null, true, new QuotePrice(100m, 120m, true),
            QuotePrice.Empty, QuotePrice.Empty, DateTimeOffset.UnixEpoch).WithFabrics([QuoteItemOptionFabric.Create(0, new FabricId(5), "Саржа", 1.5m)]);
        option.SetManualAudit("Знижка", new QuotePerson(new UserId(5), "Олена"), DateTimeOffset.UnixEpoch);
        var item = QuoteItem.Create(0, QuoteItemKind.CustomSewing, null, new QuoteItemTexts(null, "Фартух", null, null,
            null, null, null, null), [option], [QuoteItemLine.Create(0, QuoteItemLineKind.Operation, 155, "Шов", "хв", 1m, 12m)]);
        var source = Quote.Create(new QuoteNumber(2026, 11, 1), QuoteKind.Request, new QuotePerson(new UserId(5), "Олена"),
            new QuoteHeader("Клієнт", ClientSeven, "Іван", "Агро", null, null), [item], DateTimeOffset.UnixEpoch).Value;
        source.MarkSent(DateTimeOffset.UnixEpoch);

        var copy = source.CopyAs(new QuoteNumber(2026, 11, 2), new QuotePerson(new UserId(1), "Директор"), DateTimeOffset.UnixEpoch);

        var copied = copy.Items.Single();
        Assert.Multiple(() =>
        {
            Assert.That(copy.Status, Is.EqualTo(QuoteStatus.Draft));
            Assert.That(copy.Number, Is.EqualTo("2-11-2026"));
            Assert.That(copy.ResponsibleName, Is.EqualTo("Директор"));
            Assert.That(copy.Customer, Is.EqualTo(ClientSeven));
            Assert.That(copied, Is.Not.SameAs(item));
            Assert.That(copied.Options.Single().Retail.Amount, Is.EqualTo(120m));
            Assert.That(copied.Options.Single().ManualReason, Is.EqualTo("Знижка"));
            Assert.That(copied.Options.Single().FabricMeters, Is.EqualTo(1.5m));
            Assert.That(copied.Lines.Single().ManualMinutes, Is.EqualTo(12m));
            Assert.That(copy.NewEvents.Single().Details, Is.EqualTo("Копія КП 1-11-2026"));
        });
    }
}
