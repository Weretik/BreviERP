namespace Correspondence.Application.Features.Letters.Shared.Cards;

/// <summary>The card a request names: a client or a lead, exactly one.</summary>
public sealed record CardTarget(Guid? CustomerId, long? LeadId)
{
    public const string OneCard = "Вкажіть клієнта або лід.";

    public bool IsOne => (CustomerId is { } customer && customer != Guid.Empty && LeadId is null)
                         || (LeadId is > 0 && CustomerId is null);
}
