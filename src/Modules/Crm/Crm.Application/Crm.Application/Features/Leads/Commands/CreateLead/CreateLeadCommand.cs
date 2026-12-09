using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;

namespace Crm.Application.Features.Leads.Commands.CreateLead;

/// <summary>«Додати лід» (R-15): a lead a manager found himself; with `takeForMe` it is his at once.</summary>
public sealed record CreateLeadCommand(LeadActor Actor, CreateLeadInput Input) : ICommand<Result<LeadDetailResponse>>;
