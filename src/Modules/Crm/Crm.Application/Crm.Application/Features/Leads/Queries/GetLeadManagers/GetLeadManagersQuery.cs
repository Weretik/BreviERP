using Crm.Application.Features.Leads.Shared;

namespace Crm.Application.Features.Leads.Queries.GetLeadManagers;

/// <summary>Active Managers a lead can be given to, by name (R-14).</summary>
public sealed record GetLeadManagersQuery : IQuery<Result<IReadOnlyList<LeadManagerResponse>>>;
