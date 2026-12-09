using Crm.Application.Abstractions.Customers.KeepinCrm;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Application.Abstractions.Leads;

/// <summary>
/// Reads every KeepinCRM lead (GET /clients with q[lead_true]=true), page by page (LEAD-001 R-16). Throws
/// <see cref="KeepinCrmClientsUnavailableException"/> when KeepinCRM cannot be read.
/// </summary>
public interface IKeepinCrmLeadSource
{
    Task<IReadOnlyList<LeadKeepinCard>> GetAllAsync(CancellationToken cancellationToken);
}
