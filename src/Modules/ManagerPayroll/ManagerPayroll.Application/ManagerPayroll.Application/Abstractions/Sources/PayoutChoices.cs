namespace ManagerPayroll.Application.Abstractions.Sources;

/// <summary>What a salary may be paid from and filed under in «Бухгалтерія».</summary>
/// <param name="EarliestDate">The first day of the current books; a payout cannot be earlier.</param>
public sealed record PayoutChoices(
    DateOnly EarliestDate,
    IReadOnlyList<PayoutAccountDto> Accounts,
    IReadOnlyList<PayoutCategoryDto> Categories);

/// <summary>An account or cash box in UAH; a payout from it cannot be earlier than <paramref name="OpeningDate"/>.</summary>
public sealed record PayoutAccountDto(Guid Id, string Name, DateOnly OpeningDate);

/// <summary>An expense category; <paramref name="ParentName"/> is null for a root.</summary>
public sealed record PayoutCategoryDto(Guid Id, string Name, string? ParentName);
