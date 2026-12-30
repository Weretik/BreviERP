namespace Correspondence.Api.Endpoints.Unsorted.ReturnLetters;

/// <param name="LetterIds">1 to 100 letters of the own mailbox.</param>
public sealed record ReturnLettersRequest(IReadOnlyList<Guid> LetterIds);
