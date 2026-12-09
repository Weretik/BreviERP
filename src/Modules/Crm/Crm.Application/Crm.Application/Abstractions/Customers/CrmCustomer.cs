using Crm.Domain.Quotes.ValueObjects;

namespace Crm.Application.Abstractions.Customers;

/// <summary>A client a Crm record links to: its ids for the КП and the name a task or calculation shows.</summary>
public sealed record CrmCustomer(QuoteCustomer Ids, string Name);
