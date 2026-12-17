namespace Identity.Application.Features.AccessTokens.Commands.RevokeStaffAccessToken;

public sealed class RevokeStaffAccessTokenValidator : AbstractValidator<RevokeStaffAccessTokenCommand>
{
    public RevokeStaffAccessTokenValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Невідомий користувач.");
        RuleFor(x => x.TokenId).NotEqual(Guid.Empty).WithMessage("Невідомий токен.");
    }
}
