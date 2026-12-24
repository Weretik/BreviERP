using System.Text.Json.Nodes;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;
using static UnitTests.Counterparties.Customers.KeepinCrm.ClientSync.KeepinCrmClientSyncFixture;

namespace UnitTests.Counterparties.Customers.KeepinCrm.Fields;

/// <summary>«Вид діяльності» and «Кількість працівників» come from the client's KeepinCRM custom fields (CP-002 R-09).</summary>
[TestFixture]
public sealed class KeepinCrmClientProfileTests
{
    [Test]
    public void The_parser_reads_the_activity_and_the_employee_range_from_the_client_fields()
    {
        var client = KeepinCrmClientParser.ParsePage(JsonNode.Parse("""
            {"items":[{"id":30,"company":"Папір-Мал ТОВ",
              "custom_fields":[{"name":"Вид діяльності","value":"Виробництво паперу та картону"},
                               {"name":"Кількість працівників","value":"40-100"},{"name":"Регіон","value":"Київ"}]}]}
            """)).Clients.Single();

        Assert.That(client.Profile, Is.EqualTo(new KeepinCrmClientProfile("Виробництво паперу та картону", "40-100")));
    }

    [TestCase("""{"Сфера діяльності":"Торгівля","Кількість співробітників":["100–250"]}""", "Торгівля", "100–250")]
    [TestCase("""{"Вид деятельности":"Логистика","Количество сотрудников":"10"}""", "Логистика", "10")]
    public void The_parser_knows_other_names_and_a_field_map(string fields, string activity, string employees)
    {
        var client = KeepinCrmClientParser.ParsePage(JsonNode.Parse(
            $$"""{"items":[{"id":31,"company":"ТОВ","custom_fields":{{fields}}}]}""")).Clients.Single();

        Assert.That(client.Profile, Is.EqualTo(new KeepinCrmClientProfile(activity, employees)));
    }

    [Test]
    public void The_parser_reads_the_number_of_workers_as_written()
    {
        var client = KeepinCrmClientParser.ParsePage(JsonNode.Parse(
            """{"items":[{"id":33,"company":"Папір-Мал ТОВ","custom_fields":[{"name":"Кількість робітників","value":"40 - 100"}]}]}"""))
            .Clients.Single();

        Assert.That(client.Profile, Is.EqualTo(new KeepinCrmClientProfile(null, "40 - 100")));
    }

    [Test]
    public void A_client_without_such_fields_has_no_profile() =>
        Assert.That(KeepinCrmClientParser.ParsePage(JsonNode.Parse("""{"items":[{"id":32,"company":"ТОВ"}]}"""))
            .Clients.Single().Profile, Is.Null);

    [Test]
    public async Task The_sync_fills_the_profile_of_the_card_it_owns_and_skips_a_bad_employee_count()
    {
        var store = new Store([]);
        var good = Client("10", "Папір-Мал ТОВ") with { Profile = new KeepinCrmClientProfile("Виробництво паперу", "40-100") };
        var bad = Client("11", "ТОВ Інше") with { Profile = new KeepinCrmClientProfile("Торгівля", "багато") };

        await Sync(store, good, bad).RunAsync(false, false, CancellationToken.None);

        var first = store.Added.Single(x => x.DisplayName == "Папір-Мал ТОВ");
        var second = store.Added.Single(x => x.DisplayName == "ТОВ Інше");
        Assert.Multiple(() =>
        {
            Assert.That((first.ActivityType, first.EmployeeCount?.Value), Is.EqualTo(("Виробництво паперу", "40-100")));
            Assert.That((second.ActivityType, second.EmployeeCount?.Value), Is.EqualTo(("Торгівля", (string?)null)));
        });
    }
}
