namespace Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;

/// <summary>The signed-in person's tokens for «Мій кабінет → Токени CLI» (CLI-001 SC-08).</summary>
public sealed record GetMyAccessTokensQuery : IQuery<Result<IReadOnlyList<AccessTokenListItem>>>;
