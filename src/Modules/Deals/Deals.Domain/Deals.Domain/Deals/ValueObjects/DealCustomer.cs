namespace Deals.Domain.Deals.ValueObjects;

/// <summary>
/// The client of a deal: the public id of a client of «Контрагенти › Клієнти» (Counterparties), kept as a value
/// without a foreign key, and the name as it was when the deal was saved. Without a link only the name is known.
/// </summary>
public readonly record struct DealCustomer
{
    private DealCustomer(Guid? publicId, string? name)
    {
        PublicId = publicId;
        Name = name;
    }

    public Guid? PublicId { get; }
    public string? Name { get; }

    public bool IsLinked => PublicId is not null;

    public static DomainResult<DealCustomer> Create(Guid? publicId, string? name)
    {
        var text = Deal.Clean(name);
        if (text?.Length > Deal.NameMaxLength) return DealErrors.NameTooLong;
        return new DealCustomer(publicId == Guid.Empty ? null : publicId, text);
    }
}
