using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;

namespace Crm.Application.Features.Leads.Queries.GetLeads;

/// <summary>The «Ліди» table (R-04, R-13): every lead, newest first, with search, a scope chip, category, stage and source.</summary>
/// <param name="Scope">`All` (default), `Mine`, `Free`.</param>
/// <param name="Stage">A <see cref="Crm.Domain.Leads.Enums.LeadStage"/> name, or `Open` for every stage still in work.</param>
/// <param name="Source">`Sheet`, `KeepinCrm` or `Manual`; empty for every source.</param>
public sealed record GetLeadsQuery(
    LeadActor Actor,
    string? Search,
    string? Scope,
    string? Category,
    string? Stage,
    int Page,
    int PageSize,
    string? Source = null) : IQuery<Result<LeadPageResponse>>;
