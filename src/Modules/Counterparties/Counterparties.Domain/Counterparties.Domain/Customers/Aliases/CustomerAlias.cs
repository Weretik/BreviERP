using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;

namespace Counterparties.Domain.Customers.Aliases;

/// <summary>Another name the client is known by (CP-004 R-02): a brand, a short or an old name. A part of the root.</summary>
public sealed class CustomerAlias : BaseEntity<CustomerAliasId>
{
    public const int NameMaxLength = 300;

    public CustomerId CustomerId { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private CustomerAlias() { }

    internal static DomainResult<CustomerAlias> Create(string? name, DateTimeOffset now)
    {
        var alias = new CustomerAlias { Id = CustomerAliasId.New(now), CreatedAt = now };
        var renamed = alias.Rename(name);
        return renamed.IsFailure ? renamed.Error! : alias;
    }

    internal DomainResult Rename(string? name)
    {
        var clean = CustomerText.Required(name, NameMaxLength, "name");
        if (clean.IsFailure) return clean.Error!;
        Name = clean.Value;
        return DomainResult.Success();
    }

    internal void MoveTo(CustomerId customerId) => CustomerId = customerId;

    internal bool IsNamed(string? name) => name is not null && CustomerText.Normalize(Name) == CustomerText.Normalize(name);
}
