namespace Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;

/// <summary>A line («job») of a KeepinCRM agreement: title, SKU as text, amount, price and line total.</summary>
public sealed record KeepinCrmAgreementJob(string? Title, string? Sku, decimal? Quantity, decimal? Price, decimal? Total);
