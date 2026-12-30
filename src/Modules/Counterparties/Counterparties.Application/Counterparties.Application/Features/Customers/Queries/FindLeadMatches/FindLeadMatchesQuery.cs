using Counterparties.Contracts.Customers.Leads;

namespace Counterparties.Application.Features.Customers.Queries.FindLeadMatches;

/// <summary>Cards that may already be the lead's company (LEAD-003 R-02).</summary>
public sealed record FindLeadMatchesQuery(LeadCustomerQuery Lead) : IQuery<IReadOnlyList<LeadCustomerMatch>>;
