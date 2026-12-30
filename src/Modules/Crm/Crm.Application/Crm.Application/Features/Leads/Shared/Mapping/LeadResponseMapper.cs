using Crm.Domain.Leads;
using Crm.Application.Features.Leads.Shared;
using Crm.Domain.Leads.Enums;

namespace Crm.Application.Features.Leads.Shared.Mapping;

internal static class LeadResponseMapper
{
    /// <summary>SQL-translatable projection for lists and «Мій день».</summary>
    public static IQueryable<LeadSummaryResponse> ToSummaries(this IQueryable<Lead> leads, DateTimeOffset now) =>
        leads.Select(x => new LeadSummaryResponse(
            x.Id.Value,
            x.SourceId,
            x.Company,
            x.Category,
            x.Region,
            x.Industry,
            x.CallReason,
            x.Stage.ToString(),
            x.OwnerUserId == null ? null : new LeadPersonResponse(x.OwnerUserId.Value.Value, x.OwnerName!),
            x.LastResultName,
            x.LastCallAt,
            x.NextContactAt,
            x.NextContactAt != null && x.NextContactAt < now,
            x.CallCount,
            x.AddedOn,
            x.InSheet,
            x.Version,
            x.Source.ToString(),
            x.LastOutcome == null ? null : x.LastOutcome.Value.ToString(),
            x.LastComment,
            x.Contacts,
            x.Email,
            x.WhomToCall,
            x.ConvertedCustomerId != null));

    public static LeadDetailResponse ToDetail(this Lead lead, string? categoryDescription, long? openTaskId,
        DateTimeOffset now) =>
        new(lead.Id.Value,
            lead.SourceId,
            lead.Company,
            lead.Category,
            categoryDescription,
            lead.AddedOn,
            lead.Region,
            lead.Industry,
            lead.Scale,
            lead.Signal,
            lead.SignalDate,
            lead.FactOrPlan,
            lead.SignalUrl,
            lead.VolumeReason,
            lead.Offer,
            lead.Website,
            lead.Contacts,
            lead.WhomToCall,
            lead.TenderCheck,
            lead.CallReason,
            lead.Reliability,
            lead.Email,
            lead.SheetNotes,
            lead.InSheet,
            lead.Stage.ToString(),
            lead.OwnerUserId is { } owner ? new LeadPersonResponse(owner.Value, lead.OwnerName!) : null,
            lead.TakenAt,
            lead.LastResultName,
            lead.LastCallAt,
            lead.NextContactAt,
            lead.NextContactAt < now,
            lead.CallCount,
            openTaskId,
            lead.ToCalls(),
            lead.Version,
            lead.Source.ToString(),
            lead.KeepinCrmClientId,
            lead.Note,
            lead.LastOutcome?.ToString(),
            lead.LastComment,
            lead.ToClientLink());

    /// <summary>A converted lead in the client card (LEAD-003 R-09).</summary>
    public static CustomerLeadResponse ToCustomerLead(this Lead lead) =>
        new(lead.Id.Value, lead.Company, lead.Source.ToString(),
            lead.OwnerUserId is { } owner ? new LeadPersonResponse(owner.Value, lead.OwnerName!) : null,
            lead.ConvertedAt!.Value, new LeadPersonResponse(lead.ConvertedByUserId!.Value.Value, lead.ConvertedByName!),
            lead.Note, lead.ToCalls());

    private static LeadClientLinkResponse? ToClientLink(this Lead lead) => lead.IsConverted
        ? new LeadClientLinkResponse(lead.ConvertedCustomerPublicId!.Value, lead.ConvertedCustomerName!,
            lead.ConvertedAt!.Value, new LeadPersonResponse(lead.ConvertedByUserId!.Value.Value, lead.ConvertedByName!))
        : null;

    /// <summary>Newest first.</summary>
    private static LeadCallResponse[] ToCalls(this Lead lead) =>
        lead.Calls.OrderByDescending(x => x.At).ThenByDescending(x => x.Id)
            .Select(x => new LeadCallResponse(x.Id, new LeadPersonResponse(x.ByUserId.Value, x.ByName), x.At, x.ResultId.Value,
                x.ResultName, x.Outcome.ToString(), x.Comment, x.NextContactAt))
            .ToArray();

    public static LeadCallResultResponse ToResponse(this LeadCallResult x) =>
        new(x.Id.Value, x.Name, x.Outcome.ToString(), x.RetryDays, x.IsActive, x.Position);
}
