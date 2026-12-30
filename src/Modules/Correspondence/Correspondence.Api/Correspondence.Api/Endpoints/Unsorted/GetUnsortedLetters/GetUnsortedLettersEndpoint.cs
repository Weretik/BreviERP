using Correspondence.Application.Features.Letters.Queries.GetUnsortedLetters;

namespace Correspondence.Api.Endpoints.Unsorted.GetUnsortedLetters;

internal static class GetUnsortedLettersEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getUnsortedLetters")
            .WithSummary("A page of the own letters that fit no card or several, newest first")
            .WithDescription("«Нерозібрані листи» (MAIL-001 R-08), page access:unsorted-letters. Only the signed-in person's " +
                             "own mailbox. cards names the cards that fit when there are several. hidden=true lists the " +
                             "hidden letters; search takes words of the subject, name or address.")
            .Produces<UnsortedLettersDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken, bool hidden = false, string? search = null, int page = 1,
        int pageSize = GetUnsortedLettersQuery.DefaultPageSize) =>
        (await sender.Send(new GetUnsortedLettersQuery(StaffClaims.Id(user), hidden, search, page, pageSize),
            cancellationToken)).ToHttpResult();
}
