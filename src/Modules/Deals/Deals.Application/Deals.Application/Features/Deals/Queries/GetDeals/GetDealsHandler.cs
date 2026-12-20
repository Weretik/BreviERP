using BuildingBlocks.Domain.Identifiers.People;
using Deals.Application.Abstractions.Counterparties;
namespace Deals.Application.Features.Deals.Queries.GetDeals;

/// <summary>
/// Reads without tracking and pages in SQL (database rules 1): stage, client and responsible are equality filters and the opened period a range on indexed
/// columns (Kyiv days, both included), the search is one escaped <c>LIKE</c> per word on the trigram-indexed <c>SearchText</c> (title and client).
/// </summary>
public sealed class GetDealsHandler(IDealsDbContext db, IDealCustomerLookup customers)
    : IQueryHandler<GetDealsQuery, Result<DealsPageDto>>
{
    public async ValueTask<Result<DealsPageDto>> Handle(GetDealsQuery query, CancellationToken cancellationToken)
    {
        var rows = db.Deals.AsNoTracking();
        var stage = Deal.Clean(query.Stage);
        if (stage is not null) rows = rows.Where(x => x.StageName == stage);
        if (query.CustomerId is { } customerId)
        {
            // CARD-001 R-04: deals of the client and of clients merged into it, and KeepinCRM deals whose client was
            // not in Brevi yet but has the card's name now.
            var link = await customers.FindLinkAsync(customerId, cancellationToken);
            var ids = (link?.PublicIds ?? [customerId]).Select(x => (Guid?)x).ToList();
            var names = (link?.Names ?? []).ToList();
            rows = rows.Where(x => ids.Contains(x.CustomerPublicId)
                                   || (x.CustomerPublicId == null && x.CustomerName != null
                                       && names.Contains(x.CustomerName.Trim())));
        }
        if (query.ResponsibleUserId is { } userId)
        {
            var responsible = new UserId(userId);
            rows = rows.Where(x => x.ResponsibleUserId == responsible);
        }
        if (query.OpenedFrom is { } from)
        {
            var start = DealPeriod.StartOf(from);
            rows = rows.Where(x => x.OpenedAt >= start);
        }
        if (query.OpenedTo is { } to)
        {
            var end = DealPeriod.StartOf(to.AddDays(1));
            rows = rows.Where(x => x.OpenedAt < end);
        }
        rows = rows.WhereSearchText(query.Search);

        var total = await rows.CountAsync(cancellationToken);
        var totals = (await rows.GroupBy(x => x.Total.Currency)
                .Select(x => new { Currency = x.Key, Count = x.Count(), Amount = x.Sum(d => d.Total.Amount) })
                .ToListAsync(cancellationToken))
            .OrderByDescending(x => x.Count).Select(x => new DealCurrencyTotal(x.Currency, x.Count, x.Amount)).ToArray();
        var page = await rows.OrderByDescending(x => x.OpenedAt).ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new
            {
                x.Id, x.Title, x.CustomerPublicId, x.CustomerName, x.ResponsibleUserId, x.ResponsibleName, x.FunnelName,
                x.StageName, x.Total.Amount, x.Total.Currency, x.RetroBonus, x.Result, x.OpenedAt, x.ClosedAt,
                x.KeepinCrmAgreementId
            })
            .ToListAsync(cancellationToken);
        var items = page.Select(x => new DealSummaryDto(x.Id.Value, x.Title, x.CustomerPublicId, x.CustomerName,
                x.ResponsibleUserId?.Value, x.ResponsibleName, x.FunnelName, x.StageName, x.Amount, x.Currency,
                x.RetroBonus, x.Amount - x.RetroBonus, x.Result, x.OpenedAt, x.ClosedAt, x.KeepinCrmAgreementId?.Value))
            .ToArray();
        return Result.Success(new DealsPageDto(items, query.Page, query.PageSize, total, totals));
    }
}
