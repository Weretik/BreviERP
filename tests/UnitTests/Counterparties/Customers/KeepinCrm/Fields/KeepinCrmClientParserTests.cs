using System.Text.Json.Nodes;
using Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;

namespace UnitTests.Counterparties.Customers.KeepinCrm.Fields;

/// <summary>A KeepinCRM GET /clients page in its different shapes (CRM-002, CP-002 SC-06).</summary>
[TestFixture]
public sealed class KeepinCrmClientParserTests
{
    [Test]
    public void Parser_reads_items_company_person_phones_and_total_pages()
    {
        var page = KeepinCrmClientParser.ParsePage(JsonNode.Parse("""
            {"items":[
              {"id":10,"company":"ТОВ Нове","person":"Олена","phones":["+380671234567"],"email":"a@b.ua",
               "contacts":[{"person":"Іван","phones":["0501112233"]}],"archived":false},
              {"id":11,"company":"","person":"Петро","archived":true},
              {"company":"Без id"}
            ],"pagination":{"total_pages":3}}
            """));

        Assert.Multiple(() =>
        {
            Assert.That((page.Rows, page.TotalPages, page.Clients.Count), Is.EqualTo((3, (int?)3, 2)));
            var first = page.Clients[0];
            Assert.That((first.KeepinCrmId, first.Company, first.Person, first.Archived), Is.EqualTo(("10", "ТОВ Нове", "Олена", false)));
            Assert.That(first.Phones, Is.EqualTo(new[] { "+380671234567" }));
            Assert.That(first.Emails, Is.EqualTo(new[] { "a@b.ua" }));
            var contact = first.Contacts!.Single();
            Assert.That((contact.Id, contact.Name, contact.Phones.Single()), Is.EqualTo(((string?)null, "Іван", "0501112233")));
            Assert.That((page.Clients[1].Company, page.Clients[1].Archived), Is.EqualTo(((string?)null, true)));
        });
    }

    [Test]
    public void Parser_reads_the_creation_date_contacts_notes_and_custom_fields()
    {
        var client = KeepinCrmClientParser.ParsePage(JsonNode.Parse("""
            {"items":[{
              "id":20,"company":"ТОВ Квітка","person":"Олена","created_at":"2021-05-06T11:30:00+03:00",
              "comment":"Постійний клієнт",
              "contacts_attributes":[{"id":7,"name":"Марія","post":"Бухгалтер","phones":[{"phone":"0932223344"}],"emails":["m@k.ua"]}],
              "comments":[{"id":501,"body":"Дзвонити після обіду","created_at":"2021-06-01T09:00:00Z","user":{"name":"Аня"}},
                          "Без автора"],
              "custom_fields":[{"name":"Регіон","value":"Київ"},{"name":"Порожнє","value":""}],
              "source":{"name":"Виставка"}
            }]}
            """)).Clients.Single();

        Assert.Multiple(() =>
        {
            Assert.That(client.CreatedAt, Is.EqualTo(new DateTimeOffset(2021, 5, 6, 8, 30, 0, TimeSpan.Zero)));
            var maria = client.Contacts!.Single();
            Assert.That((maria.Id, maria.Name, maria.Position), Is.EqualTo(("7", "Марія", "Бухгалтер")));
            Assert.That((maria.Phones.Single(), maria.Emails.Single()), Is.EqualTo(("0932223344", "m@k.ua")));
            var notes = client.Notes!;
            Assert.That(notes.Select(x => x.Key), Does.Contain("comment").And.Contain("note:501").And.Contain("fields"));
            Assert.That(notes.Single(x => x.Key == "comment").Text, Is.EqualTo("Постійний клієнт"));
            var called = notes.Single(x => x.Key == "note:501");
            Assert.That((called.Text, called.Author, called.WrittenAt),
                Is.EqualTo(("Дзвонити після обіду", "Аня", (DateTimeOffset?)new DateTimeOffset(2021, 6, 1, 9, 0, 0, TimeSpan.Zero))));
            Assert.That(notes.Single(x => x.Text == "Без автора").Key, Does.StartWith("note:h"));
            Assert.That(notes.Single(x => x.Key == "fields").Text, Is.EqualTo("Джерело: Виставка\nРегіон: Київ"));
        });
    }

    [Test]
    public void A_Unix_creation_time_and_an_object_of_custom_fields_are_read_too()
    {
        var client = KeepinCrmClientParser.ParsePage(JsonNode.Parse("""
            {"items":[{"id":21,"person":"Петро","created_at":1620289800,"custom_fields":{"Розмір":"XL"}}]}
            """)).Clients.Single();

        Assert.Multiple(() =>
        {
            Assert.That(client.CreatedAt, Is.EqualTo(DateTimeOffset.FromUnixTimeSeconds(1620289800)));
            Assert.That(client.Notes!.Single().Text, Is.EqualTo("Розмір: XL"));
        });
    }
    [Test]
    public void The_published_KeepinCRM_shape_gives_the_registration_date_contact_names_positions_and_fields()
    {
        var client = KeepinCrmClientParser.ParsePage(JsonNode.Parse("""
            {"items":[{
              "id":30,"company":"Папір-Мал ТОВ","person":"Олена","email":"o@p.ua","phones":["+380671234567"],
              "registered_at":"2019-03-04T10:00:00.000+02:00","comment":"Постійний клієнт",
              "main_responsible":{"id":1,"name":"Юлія"},"tag_names":["VIP","Опт"],"source":{"id":5,"name":"Сайт"},
              "custom_fields":[{"name":"Регіон","value":"Київ"}],
              "contacts":[{"fullname":"Марія Коваль","email":"m@p.ua","phones":["0932223344"],
                "custom_fields":[{"name":"Посада","value":"Бухгалтер"},{"name":"День народження","value":"01.02"}]}]
            }],"pagination":{"total_count":1,"total_pages":1,"current_page":1}}
            """)).Clients.Single();

        Assert.Multiple(() =>
        {
            var registered = new DateTimeOffset(2019, 3, 4, 8, 0, 0, TimeSpan.Zero);
            Assert.That(client.CreatedAt, Is.EqualTo(registered));
            var maria = client.Contacts!.Single();
            Assert.That((maria.Name, maria.Position), Is.EqualTo(("Марія Коваль", "Бухгалтер")));
            Assert.That((maria.Phones.Single(), maria.Emails.Single()), Is.EqualTo(("0932223344", "m@p.ua")));
            var comment = client.Notes!.Single(x => x.Key == "comment");
            Assert.That((comment.Text, comment.WrittenAt), Is.EqualTo(("Постійний клієнт", (DateTimeOffset?)registered)));
            Assert.That(client.Notes!.Single(x => x.Key == "fields").Text, Is.EqualTo(
                "Джерело: Сайт\nВідповідальний у KeepinCRM: Юлія\nТеги: VIP, Опт\nРегіон: Київ\nМарія Коваль — День народження: 01.02"));
        });
    }
}
