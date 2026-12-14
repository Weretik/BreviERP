using BuildingBlocks.Domain.Results;
using BuildingBlocks.Domain.Identifiers.People;
using Deals.Domain.Deals;
using Deals.Domain.Deals.KeepinCrm;
using Deals.Domain.Deals.ValueObjects;
using Deals.Domain.Stages;
using static UnitTests.Deals.Domain.DealTests;

namespace UnitTests.Deals.Domain;

/// <summary>Retro bonus, stage list, responsible employee and delete (DEAL-003 D1–D4).</summary>
public sealed class DealRetroBonusStagesDeleteTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Client = Guid.Parse("0193a1b2-0000-7000-8000-000000000001");

    private static DomainResult<DealDetails> WithBonus(decimal total, decimal bonus) =>
        DealDetails.Create("Угода", DealCustomer.Create(Client, "Клієнт").Value, default, null, null,
            DealTotal.Create(total, null).Value, bonus, null, null, Now, null);

    private static Deal Imported(DealResponsible responsible)
    {
        var d = Details(customerId: Client);
        var details = DealDetails.Create(d.Title, d.Customer, responsible, d.FunnelName, d.StageName, d.Total, 0m,
            d.Comment, d.Result, d.OpenedAt, d.ClosedAt).Value;
        return Deal.ImportFromKeepinCrm(new KeepinCrmAgreementId(1), Now, details, [], Now).Value;
    }

    [Test]
    public void The_salary_is_counted_from_the_sum_without_the_retro_bonus()
    {
        var deal = Deal.Create(WithBonus(10_000m, 1_000.005m).Value, [], null, Now).Value;
        Assert.Multiple(() =>
        {
            Assert.That(deal.Total.Amount, Is.EqualTo(10_000m));
            Assert.That(deal.RetroBonus, Is.EqualTo(1_000.01m));
            Assert.That(deal.SalaryBase, Is.EqualTo(8_999.99m));
        });
    }

    [Test]
    public void A_retro_bonus_is_neither_negative_nor_above_the_sum()
    {
        Assert.Multiple(() =>
        {
            Assert.That(WithBonus(100m, -1m).Error, Is.EqualTo(DealErrors.RetroBonusNegative));
            Assert.That(WithBonus(100m, 100.01m).Error, Is.EqualTo(DealErrors.RetroBonusAboveTotal));
            Assert.That(WithBonus(100m, 100m).IsSuccess, Is.True);
        });
    }

    [Test]
    public void A_changed_retro_bonus_is_a_change_in_Brevi()
    {
        var deal = Imported(default);
        var edited = deal.Edit(DealDetails.Create(deal.Title, DealCustomer.Create(Client, deal.CustomerName).Value,
            default, deal.FunnelName, deal.StageName, deal.Total, 50m, deal.Comment, deal.Result, deal.OpenedAt,
            deal.ClosedAt).Value, [], Now);

        Assert.Multiple(() =>
        {
            Assert.That(edited.Value, Is.True);
            Assert.That(deal.IsChangedInBrevi, Is.True);
        });
    }

    [Test]
    public void The_stage_list_is_trimmed_and_has_each_name_once()
    {
        Assert.Multiple(() =>
        {
            Assert.That(DealStage.CleanList([" Нове ", "", null, "В роботі"]).Value, Is.EqualTo(new[] { "Нове", "В роботі" }));
            Assert.That(DealStage.CleanList(["Нове", "нове"]).Error, Is.EqualTo(DealStageErrors.Duplicate));
            Assert.That(DealStage.CleanList([new string('a', DealStage.NameMaxLength + 1)]).Error,
                Is.EqualTo(DealStageErrors.NameTooLong));
            Assert.That(DealStage.CleanList(Enumerable.Range(0, DealStage.MaxStages + 1).Select(x => $"Етап {x}")).Error,
                Is.EqualTo(DealStageErrors.TooMany));
        });
    }

    [TestCase(null, null, true)]
    [TestCase("Нове", null, true)]
    [TestCase("Своє", null, false)]
    [TestCase("З KeepinCRM", "З KeepinCRM", true)]
    public void A_deal_gets_no_stage_a_stage_of_the_list_or_keeps_its_own(string? stage, string? current, bool allowed) =>
        Assert.That(DealStage.Allows(stage, ["Нове", "В роботі"], current), Is.EqualTo(allowed));

    [Test]
    public void A_deleted_deal_is_hidden_once_and_the_import_keeps_it_deleted()
    {
        var deal = Imported(default);
        Assert.Multiple(() =>
        {
            Assert.That(deal.Delete(Now).IsSuccess, Is.True);
            Assert.That((deal.IsDeleted, deal.Version), Is.EqualTo((true, 1)));
            Assert.That(deal.Delete(Now).Error, Is.EqualTo(DealErrors.NotFound));
            Assert.That(deal.RefreshFromKeepinCrm(Now, Details(customerId: Client, stage: "Інший"), [], Now).Value,
                Is.EqualTo(KeepinCrmDealRefresh.DeletedInBrevi));
            Assert.That(deal.StageName, Is.EqualTo("В роботі"));
        });
    }

    [Test]
    public void The_import_links_a_name_only_responsible_of_a_deal_changed_in_Brevi_and_nothing_else()
    {
        var deal = Imported(DealResponsible.Create(null, "Олена").Value);
        deal.Edit(DealDetails.Create("Своя назва", DealCustomer.Create(Client, deal.CustomerName).Value,
            DealResponsible.Create(null, "Олена").Value, null, null, deal.Total, 0m, null, null, deal.OpenedAt,
            null).Value, [], Now);
        var snapshot = DealDetails.Create("З KeepinCRM", DealCustomer.Create(Client, deal.CustomerName).Value,
            DealResponsible.Create(new UserId(5), "Олена").Value, null, null, deal.Total, 0m, null, null, deal.OpenedAt,
            null).Value;

        var refreshed = deal.RefreshFromKeepinCrm(Now, snapshot, [], Now);

        Assert.Multiple(() =>
        {
            Assert.That(refreshed.Value, Is.EqualTo(KeepinCrmDealRefresh.ChangedInBrevi));
            Assert.That(deal.ResponsibleUserId, Is.EqualTo(new UserId(5)));
            Assert.That(deal.Title, Is.EqualTo("Своя назва"));
            Assert.That(deal.IsChangedInBrevi, Is.True);
        });
    }
}
