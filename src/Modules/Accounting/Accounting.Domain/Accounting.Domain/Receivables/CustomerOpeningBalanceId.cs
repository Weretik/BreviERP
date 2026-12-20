namespace Accounting.Domain.Receivables;

[ValueObject<Guid>]
public readonly partial struct CustomerOpeningBalanceId
{
    public static CustomerOpeningBalanceId New() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) =>
        value == Guid.Empty ? Validation.Invalid("Opening balance id must not be empty.") : Validation.Ok;
}
