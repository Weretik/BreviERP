using Correspondence.Domain.Letters.Enums;

namespace Correspondence.Api.Endpoints.Shared;

/// <summary>The direction filter by name; an unknown name fails the validator with its Ukrainian message.</summary>
internal static class LetterDirectionQuery
{
    public static LetterDirection? Read(string? direction) => direction?.Trim().ToLowerInvariant() switch
    {
        null or "" or "all" => null,
        "incoming" => LetterDirection.Incoming,
        "outgoing" => LetterDirection.Outgoing,
        _ => (LetterDirection)(-1)
    };
}
