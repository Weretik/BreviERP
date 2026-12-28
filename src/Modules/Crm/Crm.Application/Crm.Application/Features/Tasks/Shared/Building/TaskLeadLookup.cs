using BuildingBlocks.Domain.Results;
using Crm.Application.Abstractions.Tasks;
using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Tasks.Errors;

namespace Crm.Application.Features.Tasks.Shared.Building;

/// <summary>The lead a task is given about (правка 74): any lead of «Ліди», whoever has it.</summary>
internal static class TaskLeadLookup
{
    public static async Task<DomainResult<LeadId?>> FindLeadAsync(this ITaskStore store, long? id,
        CancellationToken cancellationToken)
    {
        if (id is not { } value) return DomainResult<LeadId?>.Success(null);
        var leadId = new LeadId(value);
        return await store.TaskLeads.AnyAsync(x => x.Id == leadId, cancellationToken)
            ? DomainResult<LeadId?>.Success(leadId)
            : DomainResult<LeadId?>.Failure(ManagerTaskErrors.LeadNotFound());
    }
}
