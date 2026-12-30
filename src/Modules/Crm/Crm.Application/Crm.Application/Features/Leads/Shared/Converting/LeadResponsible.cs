using BuildingBlocks.Application;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Features.Leads.Shared.Access;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Errors;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Application.Features.Leads.Shared.Converting;

/// <param name="NewOwner">Null when the lead keeps its manager.</param>
public sealed record LeadConversionPeople(LeadPerson By, LeadPerson? NewOwner);

/// <summary>Who converts a lead and who is responsible for it then (LEAD-003 R-06).</summary>
public sealed class LeadResponsible(ITaskStaffReader staff)
{
    /// <summary>The lead has no manager, or the manager's account is off.</summary>
    public async Task<bool> IsNeededAsync(Lead lead, CancellationToken cancellationToken) =>
        lead.OwnerUserId is not { } owner || await staff.FindAsync(owner.Value, cancellationToken) is null;

    public async Task<Result<LeadConversionPeople>> ResolveAsync(Lead lead, LeadActor actor, int? chosen,
        CancellationToken cancellationToken)
    {
        if (await staff.FindAsync(actor.UserId, cancellationToken) is not { } signedIn)
            return Result.Forbidden(LeadMessages.ActorUnknown);
        var by = new LeadPerson(new UserId(signedIn.UserId), signedIn.Name);
        if (!await IsNeededAsync(lead, cancellationToken)) return Result.Success(new LeadConversionPeople(by, null));
        if (chosen is not { } id) return LeadErrors.ResponsibleRequired().ToResult<LeadConversionPeople>();
        var member = id == signedIn.UserId ? signedIn : await staff.FindAssigneeAsync(id, cancellationToken);
        return member is null
            ? LeadErrors.ManagerNotFound().ToResult<LeadConversionPeople>()
            : Result.Success(new LeadConversionPeople(by, new LeadPerson(new UserId(member.UserId), member.Name)));
    }
}
