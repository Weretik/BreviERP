using Deals.Application.Features.Deals.Shared;
using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;
using Deals.Domain.Deals;
using static UnitTests.Deals.Application.DealsTestHarness;

namespace UnitTests.Deals.Application.KeepinCrm;

/// <summary>A KeepinCRM agreement in Brevi's words (DEAL-001 R-03).</summary>
public sealed class KeepinCrmDealMapperTests
{
    private static readonly DateTimeOffset Fallback = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DealResponsibleNameMatcher NoStaff = new([]);

    [Test]
    public void Missing_title_total_and_creation_time_get_safe_values()
    {
        var agreement = Agreement(9, title: null, total: null, jobs: [Job("Книга", 2m, 10m), Job("Ручка", 1m, 5m)])
            with { CreatedAt = null, Currency = null };

        var (details, lines) = KeepinCrmDealMapper.Map(agreement, null, NoStaff, Fallback).Value;

        Assert.Multiple(() =>
        {
            Assert.That(details.Title, Is.EqualTo("Угода #9"));
            Assert.That(details.Total.Amount, Is.EqualTo(25m));
            Assert.That(details.Total.Currency, Is.EqualTo("UAH"));
            Assert.That(details.OpenedAt, Is.EqualTo(Fallback));
            Assert.That(lines, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public void Long_text_is_cut_to_the_column_limits_instead_of_losing_the_deal()
    {
        var agreement = Agreement(1, title: new string('т', 900), stage: new string('е', 400),
            clientName: new string('к', 400), jobs: [Job(new string('р', 700))]);

        var mapped = KeepinCrmDealMapper.Map(agreement, null, NoStaff, Fallback);

        Assert.Multiple(() =>
        {
            Assert.That(mapped.IsSuccess, Is.True);
            Assert.That(mapped.Value.Details.Title, Has.Length.EqualTo(Deal.TitleMaxLength));
            Assert.That(mapped.Value.Details.StageName, Has.Length.EqualTo(Deal.NameMaxLength));
            Assert.That(mapped.Value.Details.Customer.Name, Has.Length.EqualTo(Deal.NameMaxLength));
            Assert.That(mapped.Value.Lines[0].Title, Has.Length.EqualTo(DealLine.TitleMaxLength));
        });
    }

    [Test]
    public void A_found_client_is_linked_with_its_brevi_name()
    {
        var id = Guid.NewGuid();

        var (details, _) = KeepinCrmDealMapper.Map(Agreement(1), new KeepinCrmCustomerMatch(id, "ТОВ «Брев»"), NoStaff, Fallback).Value;

        Assert.That((details.Customer.PublicId, details.Customer.Name), Is.EqualTo(((Guid?)id, "ТОВ «Брев»")));
    }

    [Test]
    public void A_line_without_quantity_counts_one_and_without_total_is_quantity_times_price()
    {
        var agreement = Agreement(1, jobs: [new KeepinCrmAgreementJob("Куртка", null, null, 250m, null)]);

        var line = KeepinCrmDealMapper.Map(agreement, null, NoStaff, Fallback).Value.Lines.Single();

        Assert.That((line.Quantity, line.Total), Is.EqualTo((1m, 250m)));
    }

    [Test]
    public void A_bad_currency_is_an_error()
    {
        var mapped = KeepinCrmDealMapper.Map(Agreement(1) with { Currency = "гривня" }, null, NoStaff, Fallback);

        Assert.That(mapped.Error, Is.EqualTo(DealErrors.CurrencyInvalid));
    }

    [Test]
    public void TheResponsibleIsFoundWhateverTheWordOrderCaseAndApostrophe()
    {
        var matcher = new DealResponsibleNameMatcher([
            new(7, "Юлія Мар’яненко"), new(8, "Олег Коваль"), new(9, "Коваль Олег")
        ]);

        Assert.That(matcher.Find("мар'яненко  ЮЛІЯ")?.Value, Is.EqualTo(7));
        Assert.That(matcher.Find("Олег Коваль"), Is.Null, "two employees with the same words match no one");
        Assert.That(matcher.Find("Юлія"), Is.Null);
    }
}
