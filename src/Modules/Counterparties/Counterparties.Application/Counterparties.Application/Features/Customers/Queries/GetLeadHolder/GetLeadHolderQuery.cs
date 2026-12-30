using Counterparties.Contracts.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetLeadHolder;

/// <summary>The card that has this lead now (LEAD-003): a merge moves the lead to the surviving card. Null when none.</summary>
public sealed record GetLeadHolderQuery(long LeadId) : IQuery<CustomerRef?>;
