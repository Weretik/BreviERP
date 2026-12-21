namespace Deals.Domain.Deals.ValueObjects;

/// <summary>
/// The client of a deal: the public id of a client of «Контрагенти › Клієнти» (Counterparties), kept as a value
/// without a foreign key, and the name as it was when the deal was saved. Without a link only the name is known.
/// </summary>
public readonly record struct DealCustomer
{
    private DealCustomer(Guid? publicId, string? name, DealLegalEntity? legalEntity)
    {
        PublicId = publicId;
        Name = name;
        LegalEntity = legalEntity;
    }

    public Guid? PublicId { get; }
    public string? Name { get; }

    /// <summary>Which of the client's legal entities the deal is with; null when it was not chosen (CP-004).</summary>
    public DealLegalEntity? LegalEntity { get; }

    public bool IsLinked => PublicId is not null;

    public static DomainResult<DealCustomer> Create(Guid? publicId, string? name, DealLegalEntity? legalEntity = null)
    {
        var text = Deal.Clean(name);
        if (text?.Length > Deal.NameMaxLength) return DealErrors.NameTooLong;
        if (publicId == Guid.Empty) publicId = null;
        if (publicId is null && legalEntity is not null) return DealErrors.CustomerRequired;
        return new DealCustomer(publicId, text, legalEntity);
    }
}
