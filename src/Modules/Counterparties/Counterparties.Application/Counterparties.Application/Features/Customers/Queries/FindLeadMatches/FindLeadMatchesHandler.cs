using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Application.Features.Customers.Queries.GetCustomerPhones;
using Counterparties.Application.Features.Customers.Queries.GetCustomersByNames;
using Counterparties.Contracts.Customers.Leads;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Aliases;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.Leads;

namespace Counterparties.Application.Features.Customers.Queries.FindLeadMatches;

/// <summary>
/// Two reads: every card's names (matched in memory, as other name lookups do) and the cards that share an exact value.
/// SQL finds phones by their last digits; the reason is given only when a whole number is the same.
/// </summary>
public sealed class FindLeadMatchesHandler(ICustomerReadRepository repository)
    : IQueryHandler<FindLeadMatchesQuery, IReadOnlyList<LeadCustomerMatch>>
{
    public async ValueTask<IReadOnlyList<LeadCustomerMatch>> Handle(FindLeadMatchesQuery query,
        CancellationToken cancellationToken)
    {
        var lead = query.Lead;
        var origin = LeadOrigin.Create(lead.LeadId, lead.KeepinClientId);
        if (origin.IsFailure) return [];
        var named = CompanyNameKey.From(lead.Company) is { } company
            ? new CustomerNameIndex(await repository.ListAsync(new CustomerNamesSpec(), cancellationToken)).CardsNamed(company)
            : [];
        var search = new LeadMatchSearch(origin.Value.LeadId, origin.Value.KeepinId,
            string.IsNullOrWhiteSpace(lead.TaxCode) ? null : lead.TaxCode.Trim(),
            lead.Phones.SelectMany(PhoneChannelNumbers.Split).Select(CustomerChannel.PhoneEnding).Distinct().ToList(),
            lead.Emails.Select(CustomerText.Normalize).Distinct().ToList(),
            named.Select(x => x.Id).Take(LeadMatchesSpec.Limit).ToList());

        var rows = await repository.ListAsync(new LeadMatchesSpec(search), cancellationToken);
        return rows.Select(x => new LeadCustomerMatch(x.PublicId, x.DisplayName, x.TaxIdentity, x.ResponsibleName, x.Active,
                Reasons(x, search).ToArray()))
            .Where(x => x.Reasons.Count > 0)
            .OrderBy(x => x.Reasons[0]).ThenByDescending(x => x.Active).ThenBy(x => x.DisplayName, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>In the order of <see cref="LeadMatchReason"/>.</summary>
    private static IEnumerable<LeadMatchReason> Reasons(LeadMatchRow row, LeadMatchSearch search)
    {
        if (row.Identities.Contains(new LeadMatchIdentity(LeadOrigin.Source, LeadOrigin.Type, search.LeadId)))
            yield return LeadMatchReason.Lead;
        if (search.KeepinId is { } keepinId && row.Identities.Contains(
                new LeadMatchIdentity(KeepinCrmClientIdentity.Source, KeepinCrmClientIdentity.Type, keepinId)))
            yield return LeadMatchReason.KeepinCrm;
        if (search.TaxCode is not null && row.TaxCodes.Contains(search.TaxCode)) yield return LeadMatchReason.TaxCode;
        if (row.Channels.Where(x => x.Kind == "phone").SelectMany(x => PhoneChannelNumbers.Split(x.Value))
            .Any(x => search.PhoneEndings.Contains(CustomerChannel.PhoneEnding(x))))
            yield return LeadMatchReason.Phone;
        if (row.Channels.Any(x => x.Kind == "email" && search.Emails.Contains(x.Normalized)))
            yield return LeadMatchReason.Email;
        if (search.NamedIds.Contains(row.Id)) yield return LeadMatchReason.Name;
    }
}
