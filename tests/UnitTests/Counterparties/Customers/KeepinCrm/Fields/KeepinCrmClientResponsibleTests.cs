using System.Text.Json.Nodes;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.Profile;
using Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;
using static UnitTests.Counterparties.Customers.KeepinCrm.ClientSync.KeepinCrmClientSyncFixture;

namespace UnitTests.Counterparties.Customers.KeepinCrm.Fields;

/// <summary>«Відповідальний менеджер» comes from the client's KeepinCRM main responsible (CP-002 R-10).</summary>
[TestFixture]
public sealed class KeepinCrmClientResponsibleTests
{
    [Test]
    public void The_parser_reads_the_main_responsible_name()
    {
        var clients = KeepinCrmClientParser.ParsePage(JsonNode.Parse("""
            {"items":[{"id":30,"company":"Папір-Мал ТОВ","main_responsible":{"id":5,"full_name":"Коваль Олена"}},
                      {"id":31,"company":"ТОВ Інше"}]}
            """)).Clients;

        Assert.That(clients.Select(x => x.ResponsibleName), Is.EqualTo(new[] { "Коваль Олена", null }));
    }

    [Test]
    public async Task The_sync_links_the_employee_of_the_same_name_and_keeps_an_unknown_or_shared_name_only()
    {
        var store = new Store([]);
        await Sync(store,
            Client("10", "Папір-Мал ТОВ") with { ResponsibleName = "Коваль  Олена" },
            Client("11", "ТОВ Інше") with { ResponsibleName = "Петро Невідомий" },
            Client("12", "ТОВ Третє") with { ResponsibleName = "Ірина Бондар" },
            Client("13", "ТОВ Без менеджера")).RunAsync(false, false, CancellationToken.None);

        var cards = store.Added.ToDictionary(x => x.DisplayName, x => (x.ResponsibleUserId, x.ResponsibleName));
        Assert.Multiple(() =>
        {
            Assert.That(cards["Папір-Мал ТОВ"], Is.EqualTo(((UserId?)new UserId(17), "Олена Коваль")));
            Assert.That(cards["ТОВ Інше"], Is.EqualTo(((UserId?)null, "Петро Невідомий")));
            Assert.That(cards["ТОВ Третє"], Is.EqualTo(((UserId?)null, "Ірина Бондар")));
            Assert.That(cards["ТОВ Без менеджера"], Is.EqualTo(((UserId?)null, (string?)null)));
        });
    }

    [Test]
    public async Task A_client_KeepinCRM_gives_no_responsible_keeps_its_own()
    {
        var customer = Linked(5, "10", "Папір-Мал ТОВ");
        customer.SyncResponsible(CustomerResponsible.Create(new UserId(18), "Анастасія Мельник").Value);
        var store = new Store([customer]);

        await Sync(store, Client("10", "Папір-Мал ТОВ")).RunAsync(false, false, CancellationToken.None);

        Assert.That(customer.ResponsibleName, Is.EqualTo("Анастасія Мельник"));
    }
}
