using BuildingBlocks.Domain.Identifiers.People;

namespace Crm.Domain.Leads.Conversion;

/// <summary>The client card a lead was turned into (LEAD-003); a link without a foreign key, the card is in Counterparties.</summary>
public readonly record struct LeadCustomer(CustomerId Id, Guid PublicId, string Name);
