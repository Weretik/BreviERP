using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Domain.Letters.Parts;

namespace Correspondence.Application.Features.Letters.Queries.GetUnsortedLetterFile;

/// <summary>A file of a letter of the person's own mailbox, read from Gmail now (MAIL-001 R-15).</summary>
public sealed record GetUnsortedLetterFileQuery(Guid Id, string PartId, int OwnerId) : IQuery<Result<LetterFile>>;

public sealed class GetUnsortedLetterFileValidator : AbstractValidator<GetUnsortedLetterFileQuery>
{
    public GetUnsortedLetterFileValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage(LetterMessages.UnknownLetter);
        RuleFor(x => x.PartId).NotEmpty().MaximumLength(LetterAttachment.PartIdMaxLength)
            .WithMessage(LetterMessages.FileNotFound);
        RuleFor(x => x.OwnerId).GreaterThan(0).WithMessage("Невідомий користувач.");
    }
}
