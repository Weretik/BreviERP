namespace Media.Application.Features.Files.Queries.GetMediaFileContent;

public sealed class GetMediaFileContentValidator : AbstractValidator<GetMediaFileContentQuery>
{
    public GetMediaFileContentValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage("Вкажіть документ.");
}
