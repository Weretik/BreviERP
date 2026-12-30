using System.Globalization;
using BuildingBlocks.Domain.Results;

namespace Counterparties.Domain.Customers.Leads;

/// <summary>
/// The lead a card took (LEAD-003 R-03, R-07), kept as external identities: they are unique over all cards, so one lead
/// has one card, and a merge moves them. A KeepinCRM lead is remembered as a lead, not as a KeepinCRM client: the client
/// sync marks a KeepinCRM client it no longer sees as not used.
/// </summary>
public readonly record struct LeadOrigin
{
    public const string Source = "brevi";
    public const string KeepinSource = "keepincrm";
    public const string Type = "lead";

    private LeadOrigin(string leadId, string? keepinId)
    {
        LeadId = leadId;
        KeepinId = keepinId;
    }

    public string LeadId { get; }
    public string? KeepinId { get; }

    public static DomainResult<LeadOrigin> Create(long leadId, long? keepinId) =>
        leadId <= 0 || keepinId <= 0
            ? CustomerErrors.LeadInvalid()
            : new LeadOrigin(Text(leadId), keepinId is { } id ? Text(id) : null);

    private static string Text(long id) => id.ToString(CultureInfo.InvariantCulture);
}
