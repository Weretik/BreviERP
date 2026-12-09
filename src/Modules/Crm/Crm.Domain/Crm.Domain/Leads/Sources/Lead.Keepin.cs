using BuildingBlocks.Domain.Results;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.Errors;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Domain.Leads;

/// <summary>Leads of KeepinCRM (LEAD-001 R-16). The owner, stage and calls are never touched.</summary>
public sealed partial class Lead
{
    /// <summary>A KeepinCRM lead Brevi does not have yet; a card without a name is refused.</summary>
    public static DomainResult<Lead> CreateFromKeepin(LeadKeepinCard card, DateOnly today, DateTimeOffset now)
    {
        var company = Text(card.Name, LeadLimits.ShortText);
        if (company is null || KeyOf(company).Length == 0) return LeadErrors.CompanyRequired();
        var lead = new Lead
        {
            Source = LeadSource.KeepinCrm,
            NameKey = KeyOf(company),
            Company = company,
            AddedOn = today,
            Stage = LeadStage.New,
            CreatedAt = now,
            Version = 1,
        };
        lead.ApplyKeepin(card, now);
        return lead;
    }

    /// <summary>
    /// Links the lead to the KeepinCRM client and writes its fields: a KeepinCRM lead takes every value (one also in the
    /// sheet keeps a value KeepinCRM leaves empty), a lead of another source only fills its empty fields (R-13). True when
    /// something changed.
    /// </summary>
    public bool ApplyKeepin(LeadKeepinCard card, DateTimeOffset now)
    {
        var before = Fingerprint();
        var own = Source == LeadSource.KeepinCrm;
        var linked = SourceId is not null;
        string? Pick(string? value, string? current, int max) =>
            own ? Text(value, max) ?? (linked ? current : null) : current ?? Text(value, max);

        KeepinCrmClientId = card.ClientId;
        if (own && Text(card.Name, LeadLimits.ShortText) is { } name)
        {
            Company = name;
            NameKey = KeyOf(name);
        }

        Contacts = Pick(card.Phones, Contacts, LeadLimits.LongText);
        WhomToCall = Pick(card.Person, WhomToCall, LeadLimits.ShortText);
        Email = Pick(card.Email, Email, LeadLimits.ShortText);
        Region = Pick(card.Region, Region, LeadLimits.ShortText);
        Note = Pick(card.Note, Note, LeadLimits.LongText);
        var changed = before != Fingerprint();
        SyncedAt = now;
        return changed;
    }
}
