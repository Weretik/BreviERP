using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Cards;

namespace Correspondence.Application.Features.Letters.Commands.AttachLetter;

/// <summary>The mailbox owner puts a letter into a client or lead card (MAIL-001 R-09).</summary>
public sealed record AttachLetterCommand(Guid Id, CardTarget Card, int OwnerId) : ICommand<Result>;

public sealed class AttachLetterValidator : AbstractValidator<AttachLetterCommand>
{
    public AttachLetterValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage(LetterMessages.UnknownLetter);
        RuleFor(x => x.Card).Must(x => x.IsOne).WithMessage(CardTarget.OneCard);
        RuleFor(x => x.OwnerId).GreaterThan(0).WithMessage("Невідомий користувач.");
    }
}
