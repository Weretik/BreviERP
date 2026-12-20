namespace Accounting.Domain.Receivables;

/// <summary>
/// «Дата початку обліку боргів клієнтів» (REC-001 R-01): a client's debt counts deals and payments from this Kyiv day on.
/// One row for the system; empty until the director sets it, then changed or cleared by hand.
/// </summary>
public sealed class ReceivablesPolicy : IAggregateRoot
{
    public const int ByMaxLength = 256;
    public static readonly DateOnly MinStartDate = new(2020, 1, 1);
    public static readonly DateOnly MaxStartDate = new(2100, 12, 31);

    private ReceivablesPolicy() { }

    public ReceivablesPolicyId Id { get; private set; }

    /// <summary>First Kyiv day that counts; null while not set (then every deal counts and no opening balance does).</summary>
    public DateOnly? StartDate { get; private set; }

    /// <summary>E-mail of the staff account that last changed the date.</summary>
    public string ChangedBy { get; private set; } = null!;

    public DateTimeOffset ChangedAt { get; private set; }

    /// <summary>Optimistic version: starts at 1 and grows with every saved change.</summary>
    public int Version { get; private set; }

    public static DomainResult<ReceivablesPolicy> Create(DateOnly? startDate, string by, DateTimeOffset now)
    {
        var check = Check(startDate);
        if (check.IsFailure) return check.Error!;
        return new ReceivablesPolicy
        {
            Id = ReceivablesPolicyId.Single, StartDate = startDate, ChangedBy = by, ChangedAt = now, Version = 1,
        };
    }

    /// <summary>Sets or clears the date; returns false when it is already that date (the version stays).</summary>
    public DomainResult<bool> SetStartDate(DateOnly? startDate, string by, DateTimeOffset now)
    {
        var check = Check(startDate);
        if (check.IsFailure) return check.Error!;
        if (StartDate == startDate) return false;
        StartDate = startDate;
        ChangedBy = by;
        ChangedAt = now;
        Version++;
        return true;
    }

    private static DomainResult Check(DateOnly? startDate) =>
        DomainResult.Ensure(startDate is null || (startDate >= MinStartDate && startDate <= MaxStartDate),
            () => AccountingErrors.Rule("Accounting.Receivables.StartDate",
                $"Дата початку обліку має бути між {MinStartDate:dd.MM.yyyy} і {MaxStartDate:dd.MM.yyyy}."));
}
