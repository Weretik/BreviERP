namespace Accounting.Api.Endpoints.Receivables.SetCustomerOpeningBalance;

/// <summary>Kopecks (positive: the client owes; negative: Brevi owes; 0 removes), a comment and the version seen.</summary>
public sealed record CustomerOpeningBalanceInput(long AmountMinor, string? Comment, int Version);
