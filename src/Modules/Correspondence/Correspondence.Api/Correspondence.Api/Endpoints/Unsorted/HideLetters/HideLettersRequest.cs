namespace Correspondence.Api.Endpoints.Unsorted.HideLetters;

/// <param name="LetterIds">1 to 100 letters of the own mailbox.</param>
public sealed record HideLettersRequest(IReadOnlyList<Guid> LetterIds);
