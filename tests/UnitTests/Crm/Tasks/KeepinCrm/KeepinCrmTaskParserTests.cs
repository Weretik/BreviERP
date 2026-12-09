using System.Text.Json.Nodes;
using Crm.Infrastructure.Integrations.KeepinCrm.Tasks;

namespace UnitTests.Crm.Tasks.KeepinCrm;

/// <summary>Reading a KeepinCRM GET /tasks page tolerantly (TSK-002 R-02).</summary>
public sealed class KeepinCrmTaskParserTests
{
    private const string Documented = """
        {"items":[{"id":25789589,"title":"Зателефонувати клієнту","comment":"Уточнити дату доставки","important":false,
          "overdue":false,"deadline_at":"2026-10-02T12:00:00Z","completed_at":null,
          "status":{"id":9,"name":"В роботі","kind":"task"},
          "client":{"id":16764589,"company":"ТОВ Вектум","person":"ПІБ"},
          "agreement":{"id":36144007,"title":"#725 - Замовлення з сайту"},
          "main_responsible":{"id":16,"name":"Олена Коваль","email":"info@example.com"},
          "creator":{"id":17,"name":"Ігор Петренко","email":"igor@example.com"},
          "created_at":"2026-09-30T08:00:00Z","updated_at":"2026-10-01T08:00:00Z"}],
         "pagination":{"total_count":150,"current_page":1,"total_pages":6}}
        """;

    [Test]
    public void The_documented_example_is_read_field_by_field()
    {
        var page = KeepinCrmTaskParser.ParsePage(JsonNode.Parse(Documented));
        var task = page.Tasks.Single();

        Assert.Multiple(() =>
        {
            Assert.That((page.Rows, page.TotalPages), Is.EqualTo((1, (int?)6)));
            Assert.That((task.Id, task.Title, task.Comment), Is.EqualTo((25789589L, "Зателефонувати клієнту", "Уточнити дату доставки")));
            Assert.That(task.IsImportant, Is.False);
            Assert.That(task.DeadlineAt, Is.EqualTo(new DateTimeOffset(2026, 10, 2, 12, 0, 0, TimeSpan.Zero)));
            Assert.That(task.CompletedAt, Is.Null);
            Assert.That(task.CreatedAt, Is.EqualTo(new DateTimeOffset(2026, 9, 30, 8, 0, 0, TimeSpan.Zero)));
            Assert.That(task.ClientId, Is.EqualTo(16764589L));
            Assert.That(task.DealTitle, Is.EqualTo("#725 - Замовлення з сайту"));
            Assert.That((task.Responsible!.Name, task.Responsible.Email), Is.EqualTo(("Олена Коваль", "info@example.com")));
            Assert.That(task.Creator!.Email, Is.EqualTo("igor@example.com"));
        });
    }

    [Test]
    public void Missing_and_null_fields_leave_the_task_with_its_id_only()
    {
        var page = KeepinCrmTaskParser.ParsePage(JsonNode.Parse(
            """{"tasks":[{"id":7,"title":null,"client":null,"agreement":null,"main_responsible":null},{"title":"без id"}]}"""));
        var task = page.Tasks.Single();

        Assert.Multiple(() =>
        {
            Assert.That((page.Rows, page.TotalPages), Is.EqualTo((2, (int?)null)), "the list may be `tasks`; a row without id is skipped");
            Assert.That((task.Id, task.Title, task.Comment, task.DeadlineAt, task.ClientId, task.DealTitle),
                Is.EqualTo((7L, (string?)null, (string?)null, (DateTimeOffset?)null, (long?)null, (string?)null)));
            Assert.That((task.Responsible, task.Creator, task.IsImportant), Is.EqualTo(((object?)null, (object?)null, false)));
        });
    }

    [Test]
    public void Numbers_and_flags_may_come_as_text()
    {
        var page = KeepinCrmTaskParser.ParsePage(JsonNode.Parse("""
            {"items":[{"id":"42","important":"true","client":{"id":"16764589"},"completed_at":"2026-12-01T10:00:00+02:00",
              "agreement":{"id":"36144007"}}],"pagination":{"total_pages":"3"}}
            """));
        var task = page.Tasks.Single();

        Assert.Multiple(() =>
        {
            Assert.That((task.Id, task.IsImportant, task.ClientId), Is.EqualTo((42L, true, (long?)16764589)));
            Assert.That(task.CompletedAt, Is.EqualTo(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)));
            Assert.That(task.DealTitle, Is.EqualTo("#36144007"), "an agreement without a title is named by its id");
            Assert.That(page.TotalPages, Is.EqualTo(3));
        });
    }

    [Test]
    public void An_empty_or_strange_answer_has_no_tasks()
    {
        Assert.Multiple(() =>
        {
            Assert.That(KeepinCrmTaskParser.ParsePage(null).Tasks, Is.Empty);
            Assert.That(KeepinCrmTaskParser.ParsePage(JsonNode.Parse("""{"items":"no"}""")).Rows, Is.Zero);
            Assert.That(KeepinCrmTaskParser.ParsePage(JsonNode.Parse("""[{"id":1.5},{"id":-3}]""")).Tasks, Is.Empty);
        });
    }
}
