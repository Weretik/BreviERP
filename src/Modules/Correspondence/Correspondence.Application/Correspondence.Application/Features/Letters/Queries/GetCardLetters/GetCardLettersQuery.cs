using Correspondence.Application.Abstractions.Cards;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Application.Features.Letters.Queries.GetCardLetters;

/// <summary>A page of the letters of a client or lead card, newest first (MAIL-001 R-06).</summary>
/// <param name="Direction">Only letters of this direction; null for both.</param>
public sealed record GetCardLettersQuery(CardTarget Card, CardReader Reader, LetterDirection? Direction = null,
    int Page = 1, int PageSize = GetCardLettersQuery.DefaultPageSize) : IQuery<Result<CardLettersDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

/// <param name="HasAddresses">The card has an e-mail; false explains an empty list.</param>
/// <param name="Connected">At least one mailbox is connected; false explains an empty list.</param>
public sealed record CardLettersDto(IReadOnlyList<LetterRowDto> Items, int Page, int PageSize, int Total,
    bool HasAddresses, bool Connected);
