using BuildingBlocks.Domain.Identifiers.People;

namespace Shipping.Application.Abstractions.Customers;

/// <summary>An active client of «Контрагенти»: the internal id Shipping stores and the name.</summary>
public sealed record ShippingCustomer(CustomerId Id, string Name);
