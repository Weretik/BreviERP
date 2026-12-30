using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;

namespace Crm.Application.Features.Leads.Commands.ConvertLead;

/// <summary>«Перетворити на клієнта» (LEAD-003): a client card for the lead, a new one or the chosen one.</summary>
public sealed record ConvertLeadCommand(LeadActor Actor, long Id, ConvertLeadInput Input)
    : ICommand<Result<LeadDetailResponse>>;
