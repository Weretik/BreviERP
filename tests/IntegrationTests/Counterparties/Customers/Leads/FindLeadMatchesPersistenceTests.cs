using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Application.Features.Customers.Queries.FindLeadMatches;
using Counterparties.Contracts.Customers.Leads;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Counterparties.Customers.Leads;

/// <summary>Cards that may already be the lead's company, by reason (LEAD-003 R-02).</summary>
[NonParallelizable]
public sealed class FindLeadMatchesPersistenceTests : LeadCustomerFixture
{
    private async Task<IReadOnlyList<LeadCustomerMatch>> Find(string company = "Ромашка", string? taxCode = null, long? keepinId = null,
        string[]? phones = null, string[]? emails = null, long leadId = 41)
    {
        await using var db = Context();
        return await new FindLeadMatchesHandler(new CustomerReadRepository(db)).Handle(new FindLeadMatchesQuery(
            new LeadCustomerQuery(leadId, keepinId, company, taxCode, phones ?? [], emails ?? [])), default);
    }

    [Test]
    public async Task Every_reason_is_found_and_the_surest_goes_first()
    {
        await Card("ТОВ «Ромашка»");
        await Card("Пошта", channels: ("email", "INFO@site.ua"));
        await Card("Телефон", channels: ("phone", "067 000 11 22, 050 111-22-33"));
        await Card("Код", "12345678");
        var keepin = await Card("Кіпін");
        await Card("Чужий", "87654321", channels: ("phone", "050 999 88 77"));
        await using (var db = Context())
        {
            var card = await db.Customers.Include(x => x.ExternalIdentities).SingleAsync(x => x.PublicId == keepin);
            card.AddExternalIdentity(KeepinCrmClientIdentity.Create("7").Value);
            await db.SaveChangesAsync();
        }

        await Accept(Lead(company: "Взяла лід", phones: [], emails: []));

        var found = await Find(taxCode: " 12345678 ", keepinId: 7, phones: ["+380501112233"], emails: ["info@Site.ua"]);

        Assert.That(found.Select(x => (x.DisplayName, x.Reasons.Single())), Is.EqualTo(new[]
        {
            ("Взяла лід", LeadMatchReason.Lead),
            ("Кіпін", LeadMatchReason.KeepinCrm),
            ("Код", LeadMatchReason.TaxCode),
            ("Телефон", LeadMatchReason.Phone),
            ("Пошта", LeadMatchReason.Email),
            ("ТОВ «Ромашка»", LeadMatchReason.Name),
        }));
    }

    [Test]
    public async Task One_card_has_all_its_reasons_and_a_card_not_in_use_is_marked()
    {
        await Card("Ромашка", "12345678", active: false, channels: [("phone", "0501112233"), ("email", "info@site.ua")]);

        var match = (await Find(taxCode: "12345678", phones: ["+380501112233"], emails: ["info@site.ua"])).Single();

        Assert.That(match.Active, Is.False);
        Assert.That(match.Reasons, Is.EqualTo(new[]
            { LeadMatchReason.TaxCode, LeadMatchReason.Phone, LeadMatchReason.Email, LeadMatchReason.Name }));
    }

    [Test]
    public async Task Digits_inside_two_numbers_of_one_field_are_not_a_match()
    {
        await Card("Два номери", channels: ("phone", "0671234501, 1122330"));

        Assert.That(await Find(phones: ["+380501112233"]), Is.Empty);
    }
}
