namespace Counterparties.Domain.Customers.Aliases;

public readonly record struct CustomerAliasId(Guid Value)
{
    public static CustomerAliasId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
