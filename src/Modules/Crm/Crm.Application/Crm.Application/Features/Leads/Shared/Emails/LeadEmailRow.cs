using Crm.Domain.Leads;
using Crm.Domain.Leads.Enums;

namespace Crm.Application.Features.Leads.Shared.Emails;

/// <summary>What of a lead is needed to find its letters (MAIL-001 R-04).</summary>
public sealed record LeadEmailRow(long Id, string Company, LeadStage Stage, Guid? CustomerPublicId,
    long? KeepinCrmClientId, string? Email, string? Contacts, string? WhomToCall)
{
    public static Expression<Func<Lead, LeadEmailRow>> Projection { get; } = x => new LeadEmailRow(x.Id.Value, x.Company,
        x.Stage, x.ConvertedCustomerPublicId, x.KeepinCrmClientId, x.Email, x.Contacts, x.WhomToCall);

    public bool Open => Stage is not (LeadStage.Client or LeadStage.Closed);

    public IReadOnlyList<string> Emails => LeadEmails.Of(Email, Contacts, WhomToCall);
}
