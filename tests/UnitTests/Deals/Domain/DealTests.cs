using Deals.Domain.Deals;
using Deals.Domain.Deals.KeepinCrm;
using Deals.Domain.Deals.ValueObjects;

namespace UnitTests.Deals.Domain;

/// <summary>The deal aggregate (DEAL-001 R-02, R-04, R-05): import, refresh with or without changes, lines, rules.</summary>
public sealed class DealTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Opened = new(2026, 11, 1, 9, 30, 0, TimeSpan.FromHours(2));

    internal static DealDetails Details(string title = "#725 - Замовлення з сайту", string? stage = "В роботі",
        decimal total = 500m, string? customer = "Іван Петренко", Guid? customerId = null, string? result = null) =>
        DealDetails.Create(title, DealCustomer.Create(customerId, customer).Value,
            DealResponsible.Create(null, "Олена").Value, "Продажі", stage, DealTotal.Create(total, "uah").Value, 0m,
            "Коментар", result, Opened, null).Value;

    internal static DealLineContent Line(string title = "Книга", decimal quantity = 2m, decimal price = 123.12m) =>
        DealLineContent.Create(title, "129", quantity, price, quantity * price).Value;

    private static Deal Imported(params DealLineContent[] lines) =>
        Deal.ImportFromKeepinCrm(new KeepinCrmAgreementId(1), Opened, Details(), lines, Now).Value;

    [Test]
    public void Import_keeps_every_field_the_agreement_id_and_the_lines_in_order()
    {
        var deal = Imported(Line("Книга"), Line("Ручка", 3m, 10m));

        Assert.Multiple(() =>
        {
            Assert.That(deal.Id.Value, Is.Not.EqualTo(Guid.Empty));
            Assert.That(deal.KeepinCrmAgreementId, Is.EqualTo(new KeepinCrmAgreementId(1)));
            Assert.That(deal.Title, Is.EqualTo("#725 - Замовлення з сайту"));
            Assert.That(deal.CustomerName, Is.EqualTo("Іван Петренко"));
            Assert.That(deal.CustomerPublicId, Is.Null);
            Assert.That(deal.StageName, Is.EqualTo("В роботі"));
            Assert.That(deal.Total.Amount, Is.EqualTo(500m));
            Assert.That(deal.Total.Currency, Is.EqualTo("UAH"));
            Assert.That(deal.OpenedAt, Is.EqualTo(Opened));
            Assert.That(deal.CreatedAt, Is.EqualTo(Now));
            Assert.That(deal.Version, Is.Zero);
            Assert.That(deal.Lines.Select(x => (x.Position, x.Title)), Is.EqualTo(new[] { (1, "Книга"), (2, "Ручка") }));
            Assert.That(deal.Lines[0].Total, Is.EqualTo(246.24m));
        });
    }

    [Test]
    public void A_snapshot_without_changes_touches_nothing()
    {
        var deal = Imported(Line());
        var lines = deal.Lines.ToList();

        var result = deal.RefreshFromKeepinCrm(Opened.AddDays(1), Details(), [Line()], Now.AddHours(1));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value, Is.EqualTo(KeepinCrmDealRefresh.Unchanged));
            Assert.That(deal.UpdatedAt, Is.EqualTo(Now));
            Assert.That(deal.Version, Is.Zero);
            Assert.That(deal.Lines, Is.EqualTo(lines));
            Assert.That(deal.KeepinCrmUpdatedAt, Is.EqualTo(Opened.ToUniversalTime()));
        });
    }

    [Test]
    public void A_changed_stage_updates_the_deal_and_keeps_the_lines()
    {
        var deal = Imported(Line());
        var lines = deal.Lines.ToList();

        var result = deal.RefreshFromKeepinCrm(Opened.AddDays(1), Details(stage: "Виконано", result: "successful"),
            [Line()], Now.AddHours(1));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value, Is.EqualTo(KeepinCrmDealRefresh.Updated));
            Assert.That(deal.StageName, Is.EqualTo("Виконано"));
            Assert.That(deal.Result, Is.EqualTo("successful"));
            Assert.That(deal.UpdatedAt, Is.EqualTo(Now.AddHours(1)));
            Assert.That(deal.Version, Is.EqualTo(1));
            Assert.That(deal.Lines, Is.EqualTo(lines));
            Assert.That(deal.KeepinCrmUpdatedAt, Is.EqualTo(Opened.AddDays(1).ToUniversalTime()));
        });
    }

    [Test]
    public void Changed_lines_are_replaced_as_a_whole()
    {
        var deal = Imported(Line("Книга"), Line("Ручка"));

        var result = deal.RefreshFromKeepinCrm(null, Details(), [Line("Зошит", 5m, 1m)], Now.AddHours(1));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value, Is.EqualTo(KeepinCrmDealRefresh.Updated));
            Assert.That(deal.Lines.Select(x => (x.Position, x.Title, x.Quantity)), Is.EqualTo(new[] { (1, "Зошит", 5m) }));
        });
    }

    [Test]
    public void A_linked_client_keeps_its_public_id()
    {
        var id = Guid.NewGuid();
        var deal = Imported();

        deal.RefreshFromKeepinCrm(null, Details(customerId: id, customer: "ТОВ «Брев»"), [], Now);

        Assert.That((deal.CustomerPublicId, deal.CustomerName), Is.EqualTo(((Guid?)id, "ТОВ «Брев»")));
    }

    [Test]
    public void Too_many_lines_are_refused_and_the_deal_stays_as_it_was()
    {
        var deal = Imported(Line());
        var lines = Enumerable.Range(0, Deal.MaxLines + 1).Select(_ => Line()).ToArray();

        var result = deal.RefreshFromKeepinCrm(null, Details(stage: "Інший"), lines, Now);

        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(DealErrors.TooManyLines));
            Assert.That(deal.StageName, Is.EqualTo("В роботі"));
            Assert.That(Deal.ImportFromKeepinCrm(new KeepinCrmAgreementId(2), null, Details(), lines, Now).Error,
                Is.EqualTo(DealErrors.TooManyLines));
        });
    }

    [TestCase("   ")]
    [TestCase(null)]
    public void A_deal_needs_a_title(string? title) =>
        Assert.That(DealDetails.Create(title, default, default, null, null, DealTotal.Create(0, null).Value, 0m, null,
            null, Now, null).Error, Is.EqualTo(DealErrors.TitleRequired));

    [Test]
    public void Long_title_and_names_are_refused()
    {
        var total = DealTotal.Create(0, null).Value;
        Assert.Multiple(() =>
        {
            Assert.That(DealDetails.Create(new string('a', Deal.TitleMaxLength + 1), default, default, null, null, total,
                0m, null, null, Now, null).Error, Is.EqualTo(DealErrors.TitleTooLong));
            Assert.That(DealDetails.Create("Угода", default, default, null, new string('a', Deal.NameMaxLength + 1), total,
                0m, null, null, Now, null).Error, Is.EqualTo(DealErrors.NameTooLong));
            Assert.That(DealCustomer.Create(null, new string('a', Deal.NameMaxLength + 1)).Error,
                Is.EqualTo(DealErrors.NameTooLong));
        });
    }

    [TestCase("UA")]
    [TestCase("грн")]
    [TestCase("US1")]
    public void Currency_is_a_three_letter_code(string currency) =>
        Assert.That(DealTotal.Create(1m, currency).Error, Is.EqualTo(DealErrors.CurrencyInvalid));

    [Test]
    public void Missing_currency_is_hryvnia_and_sums_are_rounded_to_kopecks()
    {
        var total = DealTotal.Create(10.005m, null).Value;
        Assert.That((total.Amount, total.Currency), Is.EqualTo((10.01m, "UAH")));
    }

    [Test]
    public void Line_rules()
    {
        Assert.Multiple(() =>
        {
            Assert.That(DealLineContent.Create(" ", null, 1, 1, 1).Error, Is.EqualTo(DealErrors.LineTitleRequired));
            Assert.That(DealLineContent.Create(new string('a', DealLine.TitleMaxLength + 1), null, 1, 1, 1).Error,
                Is.EqualTo(DealErrors.LineTitleTooLong));
            Assert.That(DealLineContent.Create("Книга", null, -1, 1, 1).Error, Is.EqualTo(DealErrors.LineQuantityNegative));
            Assert.That(DealLineContent.Create("Книга", " 129 ", 0, 1, 0).Value.Sku, Is.EqualTo("129"));
        });
    }
}
