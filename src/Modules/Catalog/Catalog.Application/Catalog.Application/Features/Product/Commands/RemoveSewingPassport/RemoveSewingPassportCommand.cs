using Catalog.Application.Features.Product.Shared.Passports;

namespace Catalog.Application.Features.Product.Commands.RemoveSewingPassport;

/// <summary>Removes the passport reference of a model; the PDF stays in the library (CAT-020 R-07).</summary>
public sealed record RemoveSewingPassportCommand(int ProductId) : ICommand<Result<SewingPassportResponse>>;
