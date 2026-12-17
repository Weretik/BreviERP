using Identity.Domain.AccessTokens;

namespace Identity.Application.Features.AccessTokens.Commands.CreateAccessToken;

public sealed class CreateAccessTokenValidator : AbstractValidator<CreateAccessTokenCommand>
{
    public CreateAccessTokenValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Вкажіть назву токена.")
            .MaximumLength(AccessToken.NameMaxLength)
            .WithMessage($"Назва токена може мати до {AccessToken.NameMaxLength} символів.");
        RuleFor(x => x.LifetimeDays)
            .Must(days => days is null || AccessTokenLifetime.AllowedDays.Contains(days.Value))
            .WithMessage("Термін дії токена: 7, 30 або 90 днів.");
    }
}
