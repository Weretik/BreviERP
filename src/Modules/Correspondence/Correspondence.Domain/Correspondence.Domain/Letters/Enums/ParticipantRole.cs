namespace Correspondence.Domain.Letters.Enums;

/// <summary>Where an address stands in a letter (MAIL-001 R-01).</summary>
public enum ParticipantRole
{
    From = 0,
    To = 1,
    Cc = 2,
    Bcc = 3
}
