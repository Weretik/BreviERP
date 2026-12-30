using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Crm.Domain.Leads.Conversion;
using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.Errors;
using Crm.Domain.Leads.Events;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Domain.Leads;

/// <summary>
/// The lead became a client (LEAD-003): a link to the client card, set once. The lead, its calls and its tasks stay.
/// </summary>
public sealed partial class Lead
{
    public CustomerId? ConvertedCustomerId { get; private set; }

    /// <summary>The client card as it was at the conversion; a card merged later is found by its lead identity.</summary>
    public Guid? ConvertedCustomerPublicId { get; private set; }

    public string? ConvertedCustomerName { get; private set; }
    public DateTimeOffset? ConvertedAt { get; private set; }
    public UserId? ConvertedByUserId { get; private set; }
    public string? ConvertedByName { get; private set; }

    /// <summary>The conversion attempt; a repeat with the same id returns the same result (R-03).</summary>
    public Guid? ConversionRequestId { get; private set; }

    public string? ConversionRequestHash { get; private set; }

    public bool IsConverted => ConvertedCustomerId is not null;

    /// <summary>
    /// Whether the lead may become a client now: once, and with a manager. Asked before a client card is touched.
    /// </summary>
    /// <param name="newOwner">The manager chosen in the window; needed when the lead has none.</param>
    public DomainResult CanConvert(LeadPerson? newOwner) =>
        IsConverted ? LeadErrors.AlreadyClient(ConvertedCustomerName)
        : OwnerUserId is null && newOwner is null ? LeadErrors.ResponsibleRequired()
        : DomainResult.Success();

    /// <summary>
    /// Any lead, whatever its stage and owner (R-01). The lead keeps its manager; <paramref name="newOwner"/> is given
    /// only when it has none or the manager left. The next contact is cleared, so the lead leaves «Мій день» (R-08).
    /// </summary>
    public DomainResult Convert(LeadCustomer customer, LeadPerson? newOwner, LeadPerson by, RequestKey request, DateTimeOffset now)
    {
        var allowed = CanConvert(newOwner);
        if (allowed.IsFailure) return allowed;
        if (newOwner is not null && OwnerUserId != newOwner.UserId)
        {
            OwnerUserId = newOwner.UserId;
            OwnerName = newOwner.Name;
            TakenAt = now;
        }

        ConvertedCustomerId = customer.Id;
        ConvertedCustomerPublicId = customer.PublicId;
        ConvertedCustomerName = customer.Name;
        ConvertedAt = now;
        ConvertedByUserId = by.UserId;
        ConvertedByName = by.Name;
        ConversionRequestId = request.Id;
        ConversionRequestHash = request.Hash;
        Stage = LeadStage.Client;
        NextContactAt = null;
        Touch(now);
        Raise(new LeadConverted(this, customer.Name));
        return DomainResult.Success();
    }
}
