namespace Counterparties.Contracts.Customers.Leads;

/// <summary>What a client card takes from a lead.</summary>
/// <param name="KeepinClientId">The KeepinCRM id of the lead, so the client sync finds this card when KeepinCRM makes it a client.</param>
/// <param name="ResponsibleUserId">Responsible for a new card, or for a card that has none.</param>
/// <param name="ActorUserId">The signed-in person, for the card's history.</param>
public sealed record LeadCustomerCard(
    long LeadId,
    long? KeepinClientId,
    string Company,
    string? TaxCode,
    string? ContactName,
    IReadOnlyList<string> Phones,
    IReadOnlyList<string> Emails,
    int ResponsibleUserId,
    int ActorUserId,
    Guid RequestId);
