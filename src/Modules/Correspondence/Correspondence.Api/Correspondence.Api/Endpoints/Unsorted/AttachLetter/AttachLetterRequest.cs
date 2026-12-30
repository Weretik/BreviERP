namespace Correspondence.Api.Endpoints.Unsorted.AttachLetter;

/// <summary>The card the letter goes to: exactly one of the two.</summary>
public sealed record AttachLetterRequest(Guid? CustomerId = null, long? LeadId = null);
