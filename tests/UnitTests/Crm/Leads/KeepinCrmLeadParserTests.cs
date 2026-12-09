using System.Text.Json.Nodes;
using Crm.Infrastructure.Integrations.KeepinCrm;

namespace UnitTests.Crm.Leads;

/// <summary>
/// The KeepinCRM leads page (LEAD-001 R-16). Not verified against the live API: the sample follows the client fixtures
/// of <c>KeepinCrmClientSyncTests</c>, and the parser must survive missing fields and other shapes.
/// </summary>
public sealed class KeepinCrmLeadParserTests
{
    [Test]
    public void Reads_name_person_phones_email_region_and_comment()
    {
        var page = KeepinCrmLeadParser.ParsePage(JsonNode.Parse("""
            {"items":[
              {"id":10,"lead":true,"company":"ТОВ Нове","person":"Олена","phones":["+380671234567"],"email":"a@b.ua",
               "contacts":[{"person":"Іван","phones":["0501112233"],"emails":["i@b.ua"]}],"region":"Київська","comment":"З сайту"},
              {"id":"11","person":"Петро","phone":"+380 50 000 00 00; 0442223344","city":"Львів","note":"Перезвонити"},
              {"company":"Без id"},
              {"id":"x","company":"Не число"}
            ],"pagination":{"total_pages":3}}
            """));

        Assert.Multiple(() =>
        {
            Assert.That((page.Rows, page.TotalPages, page.Leads.Count), Is.EqualTo((4, (int?)3, 2)));
            var first = page.Leads[0];
            Assert.That((first.ClientId, first.Name, first.Person), Is.EqualTo((10L, "ТОВ Нове", "Олена")));
            Assert.That((first.Phones, first.Email), Is.EqualTo(("+380671234567, 0501112233", "a@b.ua")));
            Assert.That((first.Region, first.Note), Is.EqualTo(("Київська", "З сайту")));
            var second = page.Leads[1];
            Assert.That((second.ClientId, second.Name, second.Person), Is.EqualTo((11L, "Петро", (string?)null)));
            Assert.That((second.Phones, second.Region, second.Note),
                Is.EqualTo(("+380 50 000 00 00, 0442223344", "Львів", "Перезвонити")));
        });
    }

    [Test]
    public void Accepts_data_or_a_bare_array_and_an_empty_answer()
    {
        Assert.Multiple(() =>
        {
            Assert.That(KeepinCrmLeadParser.ParsePage(JsonNode.Parse("""{"data":[{"id":1,"company":"А"}]}""")).Leads.Single().Name,
                Is.EqualTo("А"));
            Assert.That(KeepinCrmLeadParser.ParsePage(JsonNode.Parse("""[{"id":2,"person":"Б"}]""")).Leads.Single().Name,
                Is.EqualTo("Б"));
            var empty = KeepinCrmLeadParser.ParsePage(JsonNode.Parse("{}"));
            Assert.That((empty.Rows, empty.TotalPages, empty.Leads.Count), Is.EqualTo((0, (int?)null, 0)));
            Assert.That(KeepinCrmLeadParser.ParsePage(null).Leads, Is.Empty);
        });
    }
}
