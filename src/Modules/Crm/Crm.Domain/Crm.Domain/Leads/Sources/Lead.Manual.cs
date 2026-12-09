using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Results;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.Errors;
using Crm.Domain.Leads.Events;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Domain.Leads;

/// <summary>«Додати лід» in the admin (LEAD-001 R-15).</summary>
public sealed partial class Lead
{
    /// <summary>
    /// A lead a manager found himself. The company and a phone are required; <paramref name="takenBy"/> takes it at once.
    /// A company that already has a lead is the caller's check (<see cref="LeadErrors.DuplicateCompany"/>): it needs the
    /// other leads.
    /// </summary>
    public static DomainResult<Lead> CreateManual(LeadManualDraft draft, DateOnly today, DateTimeOffset now,
        RequestKey? request = null, LeadPerson? takenBy = null)
    {
        var company = Text(draft.Company, LeadLimits.ShortText);
        if (company is null || KeyOf(company).Length == 0) return LeadErrors.CompanyRequired();
        var phone = Text(draft.Phone, LeadLimits.LongText);
        if (phone is null) return LeadErrors.PhoneRequired();

        var lead = new Lead
        {
            Source = LeadSource.Manual,
            NameKey = KeyOf(company),
            Company = company,
            Contacts = phone,
            Email = Text(draft.Email, LeadLimits.ShortText),
            Region = Text(draft.Region, LeadLimits.ShortText),
            Industry = Text(draft.Industry, LeadLimits.ShortText),
            WhomToCall = Text(draft.WhomToCall, LeadLimits.ShortText),
            Note = Text(draft.Comment, LeadLimits.LongText),
            AddedOn = today,
            RequestId = request?.Id,
            RequestHash = request?.Hash,
            Stage = LeadStage.New,
            CreatedAt = now,
            SyncedAt = now,
            Version = 1,
        };
        lead.Raise(new LeadCreated(lead));
        if (takenBy is not null) lead.Take(takenBy, now);
        return lead;
    }
}
