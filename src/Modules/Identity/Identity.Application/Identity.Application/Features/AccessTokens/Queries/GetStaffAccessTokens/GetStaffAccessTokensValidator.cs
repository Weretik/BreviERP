namespace Identity.Application.Features.AccessTokens.Queries.GetStaffAccessTokens;

public sealed class GetStaffAccessTokensValidator : AbstractValidator<GetStaffAccessTokensQuery>
{
    public GetStaffAccessTokensValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Невідомий користувач.");
    }
}
