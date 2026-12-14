using Production.Application.Features.Files.Shared;

namespace Production.Application.Features.Passports.Queries.GetProductionItemPassport;

/// <summary>The PDF bytes of an item's model passport for the print (the CDN sends no CORS headers, PRD-D73).</summary>
public sealed record GetProductionItemPassportQuery(int OrderId, int ItemId) : IQuery<Result<ProductionFileContent>>;
