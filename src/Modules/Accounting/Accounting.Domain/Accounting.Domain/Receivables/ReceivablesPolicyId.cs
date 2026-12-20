namespace Accounting.Domain.Receivables;

/// <summary>Id of the one receivables policy of the system.</summary>
[ValueObject<int>]
public readonly partial struct ReceivablesPolicyId
{
    /// <summary>The policy is one row: its id never changes.</summary>
    public static ReceivablesPolicyId Single => From(1);

    private static Validation Validate(int value) =>
        value > 0 ? Validation.Ok : Validation.Invalid("Policy id must be positive.");
}
