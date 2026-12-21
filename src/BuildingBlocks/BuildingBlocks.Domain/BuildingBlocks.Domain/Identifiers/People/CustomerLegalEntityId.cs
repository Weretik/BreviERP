namespace BuildingBlocks.Domain.Identifiers.People;

/// <summary>
/// A legal entity of a client card (CP-004). Counterparties owns it; Deals, Shipping and Accounting keep it on a deal,
/// a shipment and a payment. Shared kernel (ADR-0020).
/// </summary>
public readonly record struct CustomerLegalEntityId(Guid Value)
{
    public static CustomerLegalEntityId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    /// <summary>The id of a value that may be missing, for a value that comes from a request or another module.</summary>
    public static CustomerLegalEntityId? FromNullable(Guid? value) => value is { } id ? new CustomerLegalEntityId(id) : null;

    public override string ToString() => Value.ToString();
}
