namespace Counterparties.Application.Abstractions.Customers.Staff;

/// <summary>A staff account that may be responsible for clients, with its display name.</summary>
public sealed record CustomerStaffMember(int Id, string Name);
