namespace Identity.Application.Features.AccessTokens.Commands.RevokeAccessToken;

public sealed class RevokeAccessTokenValidator : AbstractValidator<RevokeAccessTokenCommand>
{
    public RevokeAccessTokenValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідомий токен.");
    }
}
