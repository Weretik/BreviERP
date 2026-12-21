using Production.Application.Features.Orders.Shared.Validation;
namespace Production.Application.Features.Orders.Commands.CreateProductionOrder;

/// <summary>«Передати в цех». <paramref name="RequestId"/> is new for every form; a repeat returns the same order.</summary>
/// <param name="CustomerPublicId">The client card (таблиця п.63); the order takes its name, the КП is linked to it.</param>
/// <param name="PriceTier">Retail, Wholesale or Large: the КП price kept for the owner's reports.</param>
public sealed record CreateProductionOrderInput(
    Guid RequestId,
    long QuoteId,
    Guid CustomerPublicId,
    DateOnly OrderDate,
    string? Comment,
    string PriceTier,
    IReadOnlyList<CreateProductionItemInput> Items);
