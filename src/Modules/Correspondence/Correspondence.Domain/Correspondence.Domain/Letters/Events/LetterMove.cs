namespace Correspondence.Domain.Letters.Events;

/// <summary>What the mailbox owner did to a letter's card, for «Журнал дій».</summary>
public enum LetterMove
{
    Attached = 1,
    Returned = 2
}
