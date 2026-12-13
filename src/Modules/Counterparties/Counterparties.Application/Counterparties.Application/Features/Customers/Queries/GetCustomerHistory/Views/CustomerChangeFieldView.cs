namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Views;

/// <summary>A changed field: its label, the value before and the value after.</summary>
public sealed record CustomerChangeFieldView(string Field, string? From, string? To);
