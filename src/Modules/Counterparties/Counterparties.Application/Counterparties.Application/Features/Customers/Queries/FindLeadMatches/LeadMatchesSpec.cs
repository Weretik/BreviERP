using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Leads;

namespace Counterparties.Application.Features.Customers.Queries.FindLeadMatches;

internal sealed record LeadMatchRow(CustomerId Id, Guid PublicId, string DisplayName, string? TaxIdentity,
    string? ResponsibleName, bool Active, List<string?> TaxCodes, List<LeadMatchChannel> Channels,
    List<LeadMatchIdentity> Identities);

internal sealed record LeadMatchChannel(string Kind, string Value, string Normalized);

internal sealed record LeadMatchIdentity(string Source, string Type, string ExternalId);

/// <summary>What the lead is searched by, normalized as the cards store it.</summary>
internal sealed record LeadMatchSearch(string LeadId, string? KeepinId, string? TaxCode, List<string> PhoneEndings,
    List<string> Emails, List<CustomerId> NamedIds);

/// <summary>Not merged cards that share a lead, a KeepinCRM id, a tax code, a phone, an e-mail or a name.</summary>
internal sealed class LeadMatchesSpec : Specification<Customer, LeadMatchRow>
{
    public const int Limit = 50;

    public LeadMatchesSpec(LeadMatchSearch search)
    {
        var (leadId, keepinId, taxCode, endings, emails, named) = search;
        var phones = endings.Select(x => $"%{x}%").ToList();
        Query.AsNoTracking().AsSplitQuery().Where(x => x.MergedIntoId == null && (named.Contains(x.Id)
            || (taxCode != null && x.LegalEntities.Any(e => e.TaxCode == taxCode))
            || x.ExternalIdentities.Any(i =>
                (i.Source == LeadOrigin.Source && i.Type == LeadOrigin.Type && i.ExternalId == leadId)
                || (keepinId != null && i.Source == KeepinCrmClientIdentity.Source && i.Type == KeepinCrmClientIdentity.Type
                    && i.ExternalId == keepinId))
            || x.Contacts.Any(c => c.Channels.Any(v =>
                (v.Kind == "email" && emails.Contains(v.NormalizedValue))
                || (v.Kind == "phone" && phones.Any(p => EF.Functions.Like(EF.Property<string>(v, SearchWords.Column), p)))))));
        Query.OrderBy(x => x.Id).Take(Limit);
        Query.Select(x => new LeadMatchRow(x.Id, x.PublicId, x.DisplayName, x.TaxIdentity, x.ResponsibleName, x.Active,
            x.LegalEntities.Select(e => e.TaxCode).ToList(),
            x.Contacts.SelectMany(c => c.Channels).Select(v => new LeadMatchChannel(v.Kind, v.Value, v.NormalizedValue)).ToList(),
            x.ExternalIdentities.Select(i => new LeadMatchIdentity(i.Source, i.Type, i.ExternalId)).ToList()));
    }
}
