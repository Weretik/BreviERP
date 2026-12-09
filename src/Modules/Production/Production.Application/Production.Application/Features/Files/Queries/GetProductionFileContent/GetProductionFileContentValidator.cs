using Production.Application.Features.Files.Shared;

namespace Production.Application.Features.Files.Queries.GetProductionFileContent;

public sealed class GetProductionFileContentValidator : AbstractValidator<GetProductionFileContentQuery>
{
    public GetProductionFileContentValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage(FileMessages.Id);
}
