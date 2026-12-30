using Correspondence.Application.Abstractions.Cards;

namespace Correspondence.Api.Access;

/// <summary>The signed-in person of a request.</summary>
internal static class StaffClaims
{
    /// <summary>The staff account id; 0 for nobody, which every validator refuses.</summary>
    public static int Id(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0 ? id : 0;

    /// <summary>Who opens a card, by the client card's own rule (R-07).</summary>
    public static CardReader Reader(ClaimsPrincipal user) => new(Id(user), user.IsInRole("Admin"));
}
