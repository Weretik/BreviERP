using Correspondence.Application.Abstractions.Cards;
using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Domain.Letters.Parts;

namespace Correspondence.Application.Features.Letters.Queries.GetCardLetterFile;

/// <summary>A file of a letter that this card shows, read from Gmail now (MAIL-001 R-15).</summary>
public sealed record GetCardLetterFileQuery(Guid Id, string PartId, CardTarget Card, CardReader Reader)
    : IQuery<Result<LetterFile>>;

public sealed class GetCardLetterFileValidator : AbstractValidator<GetCardLetterFileQuery>
{
    public GetCardLetterFileValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage(LetterMessages.UnknownLetter);
        RuleFor(x => x.PartId).NotEmpty().MaximumLength(LetterAttachment.PartIdMaxLength)
            .WithMessage(LetterMessages.FileNotFound);
        RuleFor(x => x.Card).Must(x => x.IsOne).WithMessage(CardTarget.OneCard);
    }
}
