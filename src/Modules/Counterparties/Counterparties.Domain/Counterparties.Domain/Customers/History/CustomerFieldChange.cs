namespace Counterparties.Domain.Customers.History;

/// <summary>One changed field of a history line: its Ukrainian label and the values before and after.</summary>
public readonly record struct CustomerFieldChange(string Field, string? From, string? To);
