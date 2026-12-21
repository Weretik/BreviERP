namespace Counterparties.Application.Abstractions.Customers.Views.Names;

/// <summary>Another name the client is known by (CP-004 R-02).</summary>
public sealed record CustomerAliasView(Guid Id, string Name);
