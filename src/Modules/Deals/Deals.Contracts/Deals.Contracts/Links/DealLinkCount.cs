namespace Deals.Contracts.Links;

/// <summary>Records of one kind linked to a deal, for the warning before it is deleted.</summary>
/// <param name="Kind">Stable code, for example <c>payments</c> or <c>production-orders</c>.</param>
/// <param name="Label">What the admin reads, in Ukrainian, for example «Оплати».</param>
public sealed record DealLinkCount(string Kind, string Label, int Count);
