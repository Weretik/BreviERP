using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Application.Features.Letters.Queries.GetUnsortedLetters;

/// <summary>
/// A page of «Нерозібрані листи» of one person's mailbox, newest first (MAIL-001 R-08), or of the letters they hid.
/// </summary>
/// <param name="Search">Words of the subject, name or address, in any order.</param>
public sealed record GetUnsortedLettersQuery(int OwnerId, bool Hidden = false, string? Search = null, int Page = 1,
    int PageSize = GetUnsortedLettersQuery.DefaultPageSize) : IQuery<Result<UnsortedLettersDto>>
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 200;
}

public sealed record UnsortedLettersDto(IReadOnlyList<UnsortedLetterDto> Items, int Page, int PageSize, int Total);

/// <param name="Cards">The cards that fit when there are several; empty when none does.</param>
public sealed record UnsortedLetterDto(LetterRowDto Letter, IReadOnlyList<CandidateCardDto> Cards);

/// <summary>A client (<paramref name="CustomerId"/>) or a lead (<paramref name="LeadId"/>) that has the address.</summary>
public sealed record CandidateCardDto(Guid? CustomerId, long? LeadId, string Name);
