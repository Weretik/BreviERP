using Accounting.Domain.Ledger;

namespace Accounting.Domain.Receivables;

/// <summary>
/// «Початковий залишок» of a client on the start date (REC-001 R-04): a debt from before Brevi kept the money, entered
/// once by the director. Positive: the client owes Brevi; negative: Brevi owes the client. The client lives in
/// Counterparties and is kept by public id, without a foreign key. Zero is no record: the handler removes it.
/// </summary>
public sealed class CustomerOpeningBalance : IAggregateRoot
{
    public const int CommentMaxLength = 500;
    public const int ByMaxLength = ReceivablesPolicy.ByMaxLength;

    private CustomerOpeningBalance() { }

    public CustomerOpeningBalanceId Id { get; private set; }
    public Guid CustomerPublicId { get; private set; }

    /// <summary>Kopecks, never zero.</summary>
    public long AmountMinor { get; private set; }

    /// <summary>Why the balance is what it is; null when not written.</summary>
    public string? Comment { get; private set; }

    /// <summary>E-mail of the staff account that last entered it.</summary>
    public string EnteredBy { get; private set; } = null!;

    public DateTimeOffset EnteredAt { get; private set; }

    /// <summary>Optimistic version: starts at 1 and grows with every saved change.</summary>
    public int Version { get; private set; }

    public static DomainResult<CustomerOpeningBalance> Create(Guid customerPublicId, long amountMinor, string? comment,
        string by, DateTimeOffset now)
    {
        var text = Clean(comment);
        var check = Check(amountMinor, text);
        if (check.IsFailure) return check.Error!;
        return new CustomerOpeningBalance
        {
            Id = CustomerOpeningBalanceId.New(), CustomerPublicId = customerPublicId, AmountMinor = amountMinor,
            Comment = text, EnteredBy = by, EnteredAt = now, Version = 1,
        };
    }

    /// <summary>A new amount or comment; returns false when both are the same (the version stays).</summary>
    public DomainResult<bool> Change(long amountMinor, string? comment, string by, DateTimeOffset now)
    {
        var text = Clean(comment);
        var check = Check(amountMinor, text);
        if (check.IsFailure) return check.Error!;
        if (AmountMinor == amountMinor && Comment == text) return false;
        AmountMinor = amountMinor;
        Comment = text;
        EnteredBy = by;
        EnteredAt = now;
        Version++;
        return true;
    }

    private static string? Clean(string? comment) => string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

    private static DomainResult Check(long amountMinor, string? comment)
    {
        if (amountMinor == 0)
            return AccountingErrors.Rule("Accounting.Receivables.Opening", "Початковий залишок не може бути нульовим.");
        if (!MoneyMinor.InRange(amountMinor))
            return AccountingErrors.Rule("Accounting.Receivables.Opening", "Початковий залишок завеликий.");
        return DomainResult.Ensure(comment is null || comment.Length <= CommentMaxLength,
            () => AccountingErrors.Rule("Accounting.Receivables.Comment",
                $"Коментар — не довше {CommentMaxLength} символів."));
    }
}
