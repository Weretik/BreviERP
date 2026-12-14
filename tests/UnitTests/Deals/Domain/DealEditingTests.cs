using BuildingBlocks.Domain;
using Deals.Domain.Deals;
using Deals.Domain.Deals.KeepinCrm;
using Deals.Domain.Deals.ValueObjects;
using static UnitTests.Deals.Domain.DealTests;

namespace UnitTests.Deals.Domain;

/// <summary>Deals made and changed in Brevi (DEAL-002 R-01, R-03–R-05).</summary>
public sealed class DealEditingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Client = Guid.Parse("0193a1b2-0000-7000-8000-000000000001");
    private static readonly RequestKey Request = RequestKey.Create(Guid.NewGuid(), new string('a', RequestKey.HashLength));

    private static DealLineContent Priced(string title = "Куртка", decimal quantity = 3m, decimal price = 10.005m) =>
        DealLineContent.Priced(title, null, quantity, price).Value;

    private static Deal Created(params DealLineContent[] lines) =>
        Deal.Create(Details(customerId: Client), lines, Request, Now).Value;

    [Test]
    public void A_priced_line_counts_its_sum_and_refuses_a_negative_price()
    {
        var line = Priced(quantity: 3m, price: 10.005m);
        Assert.Multiple(() =>
        {
            Assert.That((line.Price, line.Total), Is.EqualTo((10.01m, 30.03m)));
            Assert.That(DealLineContent.Priced("Куртка", null, 1m, -1m).Error, Is.EqualTo(DealErrors.LinePriceNegative));
        });
    }

    [Test]
    public void Create_keeps_the_client_lines_and_the_request_key()
    {
        var deal = Created(Priced("Куртка"), Priced("Штани", 1m, 5m));

        Assert.Multiple(() =>
        {
            Assert.That(deal.CustomerPublicId, Is.EqualTo(Client));
            Assert.That(deal.KeepinCrmAgreementId, Is.Null);
            Assert.That(deal.RequestId, Is.EqualTo(Request.Id));
            Assert.That(deal.RequestHash, Is.EqualTo(Request.Hash));
            Assert.That(deal.Version, Is.Zero);
            Assert.That(deal.CreatedAt, Is.EqualTo(Now));
            Assert.That(deal.Lines.Select(x => (x.Position, x.Title)), Is.EqualTo(new[] { (1, "Куртка"), (2, "Штани") }));
            Assert.That(deal.IsChangedInBrevi, Is.False);
        });
    }

    [Test]
    public void Create_needs_a_client_a_sum_not_below_zero_and_closed_not_before_opened()
    {
        var closedEarly = DealDetails.Create("Угода", DealCustomer.Create(Client, "Клієнт").Value, default, null, null,
            DealTotal.Create(0m, null).Value, 0m, null, null, Now, Now.AddDays(-1)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(Deal.Create(Details(customerId: null), [], null, Now).Error, Is.EqualTo(DealErrors.CustomerRequired));
            Assert.That(Deal.Create(Details(customerId: Client, total: -1m), [], null, Now).Error,
                Is.EqualTo(DealErrors.TotalNegative));
            Assert.That(Deal.Create(closedEarly, [], null, Now).Error, Is.EqualTo(DealErrors.ClosedBeforeOpened));
            Assert.That(Deal.Create(Details(customerId: Client), Enumerable.Repeat(Priced(), Deal.MaxLines + 1).ToList(),
                null, Now).Error, Is.EqualTo(DealErrors.TooManyLines));
        });
    }

    [Test]
    public void Edit_replaces_fields_and_lines_and_raises_the_version()
    {
        var deal = Created(Priced("Куртка"));

        var edited = deal.Edit(Details(customerId: Client, stage: "Оплачено"), [Priced("Жилет", 2m, 7m)], Now.AddHours(1));

        Assert.Multiple(() =>
        {
            Assert.That(edited.IsSuccess && edited.Value);
            Assert.That(deal.StageName, Is.EqualTo("Оплачено"));
            Assert.That(deal.Lines.Single().Title, Is.EqualTo("Жилет"));
            Assert.That(deal.Version, Is.EqualTo(1));
            Assert.That(deal.UpdatedAt, Is.EqualTo(Now.AddHours(1)));
        });
    }

    [Test]
    public void Edit_without_a_difference_writes_nothing()
    {
        var deal = Created(Priced());

        var edited = deal.Edit(Details(customerId: Client), [Priced()], Now.AddHours(1));

        Assert.Multiple(() =>
        {
            Assert.That(edited.IsSuccess && !edited.Value);
            Assert.That(deal.Version, Is.Zero);
            Assert.That(deal.UpdatedAt, Is.EqualTo(Now));
        });
    }

    [Test]
    public void A_linked_deal_cannot_lose_its_client_but_an_unlinked_import_may_stay_unlinked()
    {
        var linked = Created();
        var imported = Deal.ImportFromKeepinCrm(new KeepinCrmAgreementId(5), Now, Details(customerId: null), [], Now).Value;

        Assert.Multiple(() =>
        {
            Assert.That(linked.Edit(Details(customerId: null), [], Now).Error, Is.EqualTo(DealErrors.CustomerRequired));
            Assert.That(imported.Edit(Details(customerId: null, stage: "Нове"), [], Now).IsSuccess, Is.True);
        });
    }

    [Test]
    public void An_imported_deal_edited_in_Brevi_is_not_refreshed_from_KeepinCrm()
    {
        var deal = Deal.ImportFromKeepinCrm(new KeepinCrmAgreementId(5), Now, Details(), [], Now).Value;
        deal.Edit(Details(stage: "Змінено в Brevi"), [], Now.AddHours(1));

        var refresh = deal.RefreshFromKeepinCrm(Now.AddDays(1), Details(stage: "З KeepinCRM"), [], Now.AddDays(1));

        Assert.Multiple(() =>
        {
            Assert.That(deal.IsChangedInBrevi, Is.True);
            Assert.That(refresh.Value, Is.EqualTo(KeepinCrmDealRefresh.ChangedInBrevi));
            Assert.That(deal.StageName, Is.EqualTo("Змінено в Brevi"));
        });
    }

    [Test]
    public void A_refresh_keeps_a_never_edited_import_in_sync()
    {
        var deal = Deal.ImportFromKeepinCrm(new KeepinCrmAgreementId(5), Now, Details(), [], Now).Value;

        var first = deal.RefreshFromKeepinCrm(Now.AddDays(1), Details(stage: "Нове"), [], Now.AddDays(1));
        var second = deal.RefreshFromKeepinCrm(Now.AddDays(2), Details(stage: "Оплачено"), [], Now.AddDays(2));

        Assert.Multiple(() =>
        {
            Assert.That((first.Value, second.Value), Is.EqualTo((KeepinCrmDealRefresh.Updated, KeepinCrmDealRefresh.Updated)));
            Assert.That(deal.IsChangedInBrevi, Is.False);
            Assert.That(deal.StageName, Is.EqualTo("Оплачено"));
        });
    }
}
