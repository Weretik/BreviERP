using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Application.Features.Letters.Queries.GetUnsortedLetter;

/// <summary>A letter of the person's own mailbox, opened from «Нерозібрані листи» (MAIL-001 R-07).</summary>
public sealed record GetUnsortedLetterQuery(Guid Id, int OwnerId) : IQuery<Result<LetterDto>>;

public sealed class GetUnsortedLetterValidator : AbstractValidator<GetUnsortedLetterQuery>
{
    public GetUnsortedLetterValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage(LetterMessages.UnknownLetter);
        RuleFor(x => x.OwnerId).GreaterThan(0).WithMessage("Невідомий користувач.");
    }
}
