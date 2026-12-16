using Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;

namespace Identity.Application.Features.AccessTokens.Queries.GetStaffAccessTokens;

/// <summary>The tokens of one staff member, for the director on «Користувачі» (CLI-001 D7).</summary>
public sealed record GetStaffAccessTokensQuery(int UserId) : IQuery<Result<IReadOnlyList<AccessTokenListItem>>>;
