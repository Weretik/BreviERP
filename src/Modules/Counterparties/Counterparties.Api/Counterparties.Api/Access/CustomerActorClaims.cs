using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Api.Access;

internal static class CustomerActorClaims
{
    /// <summary>The signed-in person who works with clients; null without a user id. Admin sees every client.</summary>
    public static CustomerActor? Read(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0
            ? new CustomerActor(id, user.IsInRole("Admin"))
            : null;
}
