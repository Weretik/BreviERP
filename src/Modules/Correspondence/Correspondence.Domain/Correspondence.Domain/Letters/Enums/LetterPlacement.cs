namespace Correspondence.Domain.Letters.Enums;

/// <summary>How a letter gets to a card (MAIL-001 R-04, R-05).</summary>
public enum LetterPlacement
{
    /// <summary>By its addresses, each time it is read.</summary>
    ByAddress = 0,

    /// <summary>The mailbox owner chose the card.</summary>
    Attached = 1,

    /// <summary>The mailbox owner hid it: it belongs to nobody.</summary>
    Hidden = 2
}
