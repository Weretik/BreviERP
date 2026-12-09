using Production.Application.Features.Files.Shared;

namespace Production.Application.Features.Files.Queries.GetProductionFiles;

public sealed class GetProductionFilesValidator : AbstractValidator<GetProductionFilesQuery>
{
    public GetProductionFilesValidator()
    {
        RuleFor(x => x.Search).MaximumLength(FileMessages.MaxSearch).WithMessage(FileMessages.Search);
        RuleFor(x => x.Type).Must(ProductionFileTypes.IsKnown).WithMessage(FileMessages.Type);
        RuleFor(x => x.Page).GreaterThan(0).WithMessage(FileMessages.Page);
        RuleFor(x => x.PageSize).InclusiveBetween(1, FileMessages.MaxPageSize).WithMessage(FileMessages.PageSize);
    }
}
