using System.Globalization;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.ExternalIdentities;
using Counterparties.Domain.Customers.Leads;

namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;

/// <summary>
/// The link from a Brevi customer to KeepinCRM clients: identity keepincrm / client / id, and the source keys of the
/// contacts and notes that came from one KeepinCRM client (<c>keepincrm:&lt;id&gt;:…</c>, CP-002 R-02, R-03).
/// </summary>
public static class KeepinCrmClientIdentity
{
    public const string Source = "keepincrm";
    public const string Type = "client";

    /// <summary>The first (lowest) KeepinCRM id; it owns the client's details (CP-002 R-05).</summary>
    public static string? IdOf(Customer customer) => IdsOf(customer).FirstOrDefault();

    /// <summary>Every KeepinCRM id the client holds, lowest first; a merged client holds several.</summary>
    public static IReadOnlyList<string> IdsOf(Customer customer) => customer.ExternalIdentities
        .Where(x => x.Source == Source && x.Type == Type)
        .Select(x => x.ExternalId)
        .OrderBy(x => long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : long.MaxValue)
        .ThenBy(x => x, StringComparer.Ordinal)
        .ToArray();

    /// <summary>The card took the lead that KeepinCRM keeps under this id (LEAD-003 R-07).</summary>
    public static bool IsLead(Customer customer, string keepinCrmId) => customer.ExternalIdentities.Any(x =>
        x.Source == LeadOrigin.KeepinSource && x.Type == LeadOrigin.Type && x.ExternalId == keepinCrmId);

    public static DomainResult<CustomerExternalIdentity> Create(string keepinCrmId) =>
        CustomerExternalIdentity.Create(Source, Type, keepinCrmId);

    /// <summary>The prefix of every source key of one KeepinCRM client.</summary>
    public static string KeyPrefix(string keepinCrmId) => $"{Source}:{keepinCrmId}:";

    public static string SourceKey(string keepinCrmId, string local) => KeyPrefix(keepinCrmId) + local;
}
