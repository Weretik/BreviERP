using Catalog.Application.Features.Product.Shared.Passports;

namespace Catalog.Application.Features.Product.Queries.GetSewingPassport;

/// <summary>The passport of a model with its library file (CAT-020 R-08); also read by other modules (R-13).</summary>
public sealed record GetSewingPassportQuery(int ProductId) : IQuery<Result<SewingPassportResponse>>;
