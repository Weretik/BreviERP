using Identity.Application.Abstractions.AccessTokens;

namespace Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;

public sealed class GetMyAccessTokensHandler(ICurrentActor actors, IAccessTokenReadRepository reads)
    : IQueryHandler<GetMyAccessTokensQuery, Result<IReadOnlyList<AccessTokenListItem>>>
{
    public async ValueTask<Result<IReadOnlyList<AccessTokenListItem>>> Handle(GetMyAccessTokensQuery query,
        CancellationToken cancellationToken)
    {
        if (actors.Current is not { } actor) return Result<IReadOnlyList<AccessTokenListItem>>.Unauthorized();
        return Result.Success(await reads.ListAsync(new UserId(actor.UserId), cancellationToken));
    }
}
