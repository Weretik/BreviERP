using ActivityLog.Contracts.Actors;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Specs;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Views;
using Counterparties.Application.Features.Customers.Shared.Specs;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory;

/// <summary>
/// The card's history for whoever may open the card (CP-002 R-07). Author names come from Identity at read time, through
/// the port «Журнал дій» declares (ADR-0019): «KeepinCRM» for the sync, «Користувач #id» for an account without a name.
/// The oldest line is always «Створено картку» at the client's creation date (<see cref="CustomerHistoryOriginLine"/>).
/// </summary>
public sealed class GetCustomerHistoryHandler(
    ICustomerReadRepository customers,
    ICustomerHistoryReadRepository history,
    IActivityActorNames names) : IQueryHandler<GetCustomerHistoryQuery, Result<CustomerHistoryPage>>
{
    public const string KeepinCrmAuthor = "KeepinCRM";

    public async ValueTask<Result<CustomerHistoryPage>> Handle(GetCustomerHistoryQuery query,
        CancellationToken cancellationToken)
    {
        if (await CustomerVisibility.FindAsync(customers, query.CustomerId, query.Actor, cancellationToken) is not { } id)
            return Result.NotFound();
        var stored = await history.CountAsync(new CustomerHistoryCountSpec(id), cancellationToken);
        var hasCreated = await history.AnyAsync(new CustomerHistoryCountSpec(id, CustomerChangeActions.Created), cancellationToken);
        var origin = hasCreated ? null : await customers.FirstOrDefaultAsync(new CustomerOriginSpec(id), cancellationToken);
        var lines = await history.ListAsync(new CustomerHistoryPageSpec(id, query.Page, query.PageSize), cancellationToken);
        var authors = new Dictionary<int, string>();
        foreach (var userId in lines.Select(x => x.AuthorUserId).OfType<int>().Distinct())
            authors[userId] = await names.FindAsync(userId, cancellationToken) ?? $"Користувач #{userId}";

        var items = lines.Select(x => new CustomerChangeView(x.OccurredAt, x.AuthorUserId,
                x.AuthorUserId is { } user ? authors[user] : KeepinCrmAuthor, x.Action, x.Subject,
                x.Changes.Select(c => new CustomerChangeFieldView(c.Field, c.From, c.To)).ToArray()))
            .ToArray();
        var (all, total) = CustomerHistoryOriginLine.Add(items, stored, hasCreated, origin, query.Page, query.PageSize);
        return Result.Success(new CustomerHistoryPage(all, total, query.Page, query.PageSize));
    }
}
