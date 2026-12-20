namespace Accounting.Api.Endpoints.Receivables.SetReceivablesStartDate;

/// <summary>The start date (null clears it) and the version the director saw, 0 when never set.</summary>
public sealed record ReceivablesStartDateInput(DateOnly? StartDate, int Version);
