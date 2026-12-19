using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Specs;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Views;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory;

/// <summary>
/// The card's oldest history line «Створено картку» at the client's creation date (CP-002 R-06, Юлія 19.12 item 20).
/// A card created before history was kept (13.12.2026), or brought from KeepinCRM, has no stored «Created» line; the
/// query shows one at its creation date (KeepinCRM's date for a KeepinCRM client), so the creation date is always the
/// first line and no later change moves it.
/// </summary>
public static class CustomerHistoryOriginLine
{
    public const string UnknownAuthor = "Невідомо (до 13.12.2026)";

    /// <summary>Adds the origin line as the last item overall when the card has no stored «Created» line.</summary>
    /// <param name="stored">Stored lines of the card.</param>
    public static (IReadOnlyList<CustomerChangeView> Items, int Total) Add(IReadOnlyList<CustomerChangeView> page,
        int stored, bool hasCreatedLine, CustomerOrigin? origin, int pageNumber, int pageSize)
    {
        if (hasCreatedLine || origin is null) return (page, stored);
        var first = (pageNumber - 1) * pageSize;
        if (stored < first || stored >= first + pageSize) return (page, stored + 1);
        var line = new CustomerChangeView(origin.CreatedAt, null,
            origin.FromKeepinCrm ? GetCustomerHistoryHandler.KeepinCrmAuthor : UnknownAuthor,
            CustomerChangeActions.Created, null, []);
        return ([.. page, line], stored + 1);
    }
}
