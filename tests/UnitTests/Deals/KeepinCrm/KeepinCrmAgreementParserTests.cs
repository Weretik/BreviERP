using System.Text.Json.Nodes;
using Deals.Infrastructure.Integrations.KeepinCrm;

namespace UnitTests.Deals.KeepinCrm;

/// <summary>KeepinCRM GET /agreements pages (DEAL-001 R-03): the documented example, text numbers, missing fields.</summary>
public sealed class KeepinCrmAgreementParserTests
{
    /// <summary>The documented example of GET /agreements/{id}, as a list item.</summary>
    private const string Example = """
        {
          "id": 1,
          "title": "#725 - Замовлення з сайту",
          "total": 500,
          "currency": "UAH",
          "stage": { "name": "В роботі" },
          "funnel": { "name": "Продажі" },
          "main_responsible": { "id": 1, "name": "ПІБ" },
          "client": { "id": 7, "person": "Іван Петренко", "company": null, "lead": false },
          "comment": "Подзвонити в понеділок",
          "result": "successful",
          "jobs": [
            { "id": 1, "sku": 129, "title": "Книга", "discount": 0, "amount": 2, "price": 123.12, "cost": 99.99, "total": 246.24 }
          ],
          "created_at": "2026-11-01T09:30:00.000+02:00",
          "updated_at": "2026-11-02T10:00:00.000+02:00"
        }
        """;

    private static KeepinCrmAgreementPage Parse(string json) => KeepinCrmAgreementParser.ParsePage(JsonNode.Parse(json));

    [Test]
    public void The_documented_agreement_is_read_whole()
    {
        var page = Parse($$"""{ "agreements": [{{Example}}], "pagination": { "total_pages": 3 } }""");
        var deal = page.Agreements.Single();

        Assert.Multiple(() =>
        {
            Assert.That(page.TotalPages, Is.EqualTo(3));
            Assert.That(page.Rows, Is.EqualTo(1));
            Assert.That(deal.Id, Is.EqualTo(1));
            Assert.That(deal.Title, Is.EqualTo("#725 - Замовлення з сайту"));
            Assert.That(deal.Total, Is.EqualTo(500m));
            Assert.That(deal.Currency, Is.EqualTo("UAH"));
            Assert.That(deal.StageName, Is.EqualTo("В роботі"));
            Assert.That(deal.FunnelName, Is.EqualTo("Продажі"));
            Assert.That(deal.ResponsibleName, Is.EqualTo("ПІБ"));
            Assert.That(deal.ClientId, Is.EqualTo("7"));
            Assert.That(deal.ClientName, Is.EqualTo("Іван Петренко"));
            Assert.That(deal.Comment, Is.EqualTo("Подзвонити в понеділок"));
            Assert.That(deal.Result, Is.EqualTo("successful"));
            Assert.That(deal.CreatedAt, Is.EqualTo(new DateTimeOffset(2026, 11, 1, 7, 30, 0, TimeSpan.Zero)));
            Assert.That(deal.UpdatedAt, Is.EqualTo(new DateTimeOffset(2026, 11, 2, 8, 0, 0, TimeSpan.Zero)));
            var job = deal.Jobs.Single();
            Assert.That((job.Title, job.Sku, job.Quantity, job.Price, job.Total),
                Is.EqualTo(("Книга", "129", (decimal?)2m, (decimal?)123.12m, (decimal?)246.24m)));
        });
    }

    [Test]
    public void The_list_may_come_as_items()
    {
        var page = Parse($$"""{ "items": [{{Example}}], "pagination": { "total_pages": "1" } }""");
        Assert.That((page.Agreements.Single().Id, page.TotalPages), Is.EqualTo((1L, (int?)1)));
    }

    [Test]
    public void Numbers_sent_as_text_are_read()
    {
        var page = Parse("""
            { "agreements": [{ "id": "42", "title": "Угода", "total": "1 250,50",
              "jobs": [{ "title": "Куртка", "sku": "A-1", "amount": "3", "price": "416.83", "total": "1250.50" }] }] }
            """);
        var deal = page.Agreements.Single();
        var job = deal.Jobs.Single();

        Assert.Multiple(() =>
        {
            Assert.That(deal.Id, Is.EqualTo(42));
            Assert.That(deal.Total, Is.EqualTo(1250.50m));
            Assert.That((job.Sku, job.Quantity, job.Price, job.Total),
                Is.EqualTo(("A-1", (decimal?)3m, (decimal?)416.83m, (decimal?)1250.50m)));
        });
    }

    [Test]
    public void Missing_and_null_fields_and_missing_jobs_are_tolerated()
    {
        var page = Parse("""
            { "agreements": [
              { "id": 5, "title": null, "total": null, "stage": null, "client": null, "jobs": null },
              { "id": 6 },
              { "title": "без id" }
            ] }
            """);

        Assert.Multiple(() =>
        {
            Assert.That(page.Rows, Is.EqualTo(3));
            Assert.That(page.TotalPages, Is.Null);
            Assert.That(page.Agreements.Select(x => x.Id), Is.EqualTo(new[] { 5L, 6L }));
            Assert.That(page.Agreements.All(x => x.Title is null && x.Total is null && x.StageName is null
                                                 && x.ClientId is null && x.Jobs.Count == 0), Is.True);
        });
    }

    [Test]
    public void Archived_agreements_are_read_with_their_result()
    {
        var page = Parse("""
            { "agreements": [
              { "id": 1, "archived": true, "client": { "id": 3, "company": "ТОВ «Брев»", "person": "Іван" } },
              { "id": 2, "result": { "name": "failed" }, "closed_at": "2026-10-01T00:00:00Z" }
            ] }
            """);

        Assert.Multiple(() =>
        {
            Assert.That(page.Agreements[0].Result, Is.EqualTo("archived"));
            Assert.That(page.Agreements[0].ClientName, Is.EqualTo("ТОВ «Брев»"));
            Assert.That(page.Agreements[1].Result, Is.EqualTo("failed"));
            Assert.That(page.Agreements[1].ClosedAt, Is.EqualTo(new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero)));
        });
    }

    [Test]
    public void An_empty_or_strange_answer_is_an_empty_page()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Parse("{}").Rows, Is.Zero);
            Assert.That(Parse("""{ "agreements": "none" }""").Rows, Is.Zero);
            Assert.That(KeepinCrmAgreementParser.ParsePage(null).Rows, Is.Zero);
        });
    }
}
