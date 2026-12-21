using Production.Application.Features.Orders.Shared.Validation;
namespace Production.Application.Features.Orders.Queries.GetProductionQuoteDraft.Results;

/// <summary>The КП as the order form needs it: its sewing items with every fabric variant.</summary>
/// <param name="Embroideries">«Вишивка» rows of the КП; the form puts them into the items' applications.</param>
/// <param name="Customer">The active client card of the КП; null for a client typed by hand or a card no longer used:
/// the form then asks to pick one (таблиця п.63).</param>
/// <param name="SeesSewingRate">Admin and the head of the workshop: a null rate then means «not set on the card».</param>
public sealed record ProductionQuoteDraftResponse(
    long QuoteId, string Number, string ClientName, string ManagerName, IReadOnlyList<ProductionQuoteDraftItem> Items,
    IReadOnlyList<ProductionQuoteDraftEmbroidery> Embroideries, bool SeesSewingRate,
    ProductionQuoteDraftCustomer? Customer = null);
