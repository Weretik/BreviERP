using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Leads;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Mapping;
using Crm.Application.Features.Leads.Shared.Persistence;
using Crm.Application.Abstractions.Leads;
using Crm.Domain.Leads.Enums;

namespace Crm.Application.Features.Leads.Queries.GetLeads;

public sealed class GetLeadsHandler(ILeadStore store, TimeProvider clock)
    : IQueryHandler<GetLeadsQuery, Result<LeadPageResponse>>
{
    public async ValueTask<Result<LeadPageResponse>> Handle(GetLeadsQuery query, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var leads = store.Leads.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var number = int.TryParse(query.Search.Trim().TrimStart('№', ' '), out var n) ? n : 0;
            leads = leads.WhereEveryWord(query.Search, pattern => x => x.SourceId == number || EF.Functions.Like(EF.Property<string>(x, SearchWords.Column), pattern, SearchWords.Escape));
        }

        if (!string.IsNullOrWhiteSpace(query.Category)) leads = leads.Where(x => x.Category == query.Category);
        if (Enum.TryParse<LeadSource>(query.Source, out var source)) leads = leads.Where(x => x.Source == source);
        if (query.Stage == "Open")
            leads = leads.Where(x => x.Stage != LeadStage.Client && x.Stage != LeadStage.Closed);
        else if (Enum.TryParse<LeadStage>(query.Stage, out var stage)) leads = leads.Where(x => x.Stage == stage);

        var userId = query.Actor.UserId;
        var counts = await leads.GroupBy(_ => 1).Select(g => new
        {
            All = g.Count(),
            Mine = g.Count(x => x.OwnerUserId == new UserId(userId) && x.ConvertedCustomerId == null),
            Free = g.Count(x => x.OwnerUserId == null && x.Stage != LeadStage.Client && x.Stage != LeadStage.Closed),
        }).SingleOrDefaultAsync(cancellationToken);

        leads = query.Scope switch
        {
            // A lead that became a client left the manager's queue (LEAD-003 R-08); «Усі» still has it.
            "Mine" => leads.Where(x => x.OwnerUserId == new UserId(userId) && x.ConvertedCustomerId == null),
            "Free" => leads.Where(x => x.OwnerUserId == null && x.Stage != LeadStage.Client && x.Stage != LeadStage.Closed),
            _ => leads,
        };

        var total = await leads.CountAsync(cancellationToken);
        // Leads gone from the sheet go last; the rest newest added first.
        var items = await leads
            .OrderByDescending(x => x.InSheet || x.Source != LeadSource.Sheet)
            .ThenByDescending(x => x.AddedOn)
            .ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToSummaries(now)
            .ToListAsync(cancellationToken);

        return Result.Success(new LeadPageResponse(items, query.Page, query.PageSize, total, counts?.Mine ?? 0,
            counts?.Free ?? 0, counts?.All ?? 0));
    }
}
